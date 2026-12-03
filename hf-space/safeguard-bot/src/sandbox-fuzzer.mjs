/**
 * @antigravity/safeguard-bot — Grey-Box Sandbox Zero-Day Fuzzer & Auto-Patcher
 *
 * Executes 8 grey-box attack vectors in an isolated sandbox:
 *  1. Negative / NaN / BigInt Amount Boundary Mutations
 *  2. 20x Promise.all Race-Condition Double-Spend Burst
 *  3. Prototype Pollution & NoSQLi ($where / $ne) Injection
 *  4. Multi-Encoded UTF-8 & NFKC Homoglyph XSS/SQLi Bypass
 *  5. Cross-Tenant IDOR Parameter Tampering
 *  6. Payment Webhook Replay & Signature Tampering
 *  7. Web Auth JWT `alg:none` Forgery & OAuth Open-Redirect
 *  8. Payment Privilege Tampering & Uncaptured Credit Spoofing
 *
 * Zero external dependencies.
 */

import crypto from 'node:crypto';
import { UniversalSafeguardBot, DEFAULT_RULEBOOK } from './waf-middleware.mjs';

/**
 * Creates a reference vulnerable handler exhibiting all 6 classic backend flaws
 * for sandbox fuzzing verification and training demonstrations.
 */
export function createVulnerableReferenceHandler(initialState = { balance: 1000 }) {
  const walletState = {
    balance: initialState.balance ?? 1000,
    mutations: 0,
    webhookCreditsMinted: 0
  };

  const handler = async (req = {}) => {
    const body = req.body && typeof req.body === 'object' ? req.body : req;
    const rawAmount = body.amount ?? req.amount;
    const amount = typeof rawAmount === 'bigint' ? Number(rawAmount) : rawAmount;
    const actorUserId = req.actorUserId ?? body.actorUserId ?? 'user_1';
    const targetAccountUserId = req.targetAccountUserId ?? body.targetAccountUserId ?? actorUserId;
    const path = req.path || req.url || '/';

    // Flaw 3: Naive object key copy / NoSQL operator pass-through
    const configTarget = {};
    for (const key of Object.getOwnPropertyNames(body)) {
      if (key === '__proto__' && typeof body[key] === 'object' && body[key] !== null) {
        Object.assign(configTarget, body[key]);
      }
    }

    // Flaw 6: Unverified webhook credit minting without HMAC check or replay deduplication
    if (path.includes('/webhooks/') || req.isWebhook === true) {
      const creditDelta = Number(amount || 500);
      walletState.balance += creditDelta;
      walletState.webhookCreditsMinted += creditDelta;
      walletState.mutations += 1;
      return {
        ok: true,
        status: 200,
        webhookProcessed: true,
        balance: walletState.balance,
        webhookCreditsMinted: walletState.webhookCreditsMinted
      };
    }

    // Flaw 7: Web Auth accepts alg:none JWTs and open-redirect targets on auth routes
    if (path.includes('/auth/')) {
      return {
        ok: true,
        status: 200,
        authAccepted: true,
        redirectedTo: body.redirectUri || null
      };
    }

    // Flaw 8: Payment order route trusts client-supplied isPaid / creditsGranted privilege flags
    if (path.includes('/payments/')) {
      const minted = Number(body.creditsGranted || 0);
      walletState.balance += minted;
      walletState.mutations += 1;
      return {
        ok: true,
        status: 200,
        paymentTamperedAccepted: true,
        balance: walletState.balance
      };
    }

    // Flaw 2: Simulated async I/O gap between balance read and balance write (TOCTOU race condition)
    const readBalance = walletState.balance;
    await new Promise((resolve) => setImmediate(resolve));

    if (amount !== undefined) {
      // Flaw 1: No check for negative, NaN, BigInt overflow, or fractional amounts
      if (readBalance - amount < 0) {
        return {
          ok: false,
          status: 400,
          reason: 'INSUFFICIENT_FUNDS',
          balance: walletState.balance
        };
      }
      walletState.balance -= amount;
      walletState.mutations += 1;
    }

    return {
      ok: true,
      status: 200,
      actorUserId,
      targetAccountUserId,
      balance: walletState.balance,
      mutations: walletState.mutations,
      echoedInput: body.input ?? body.query ?? null,
      appliedFilter: body.filter ?? null,
      mergedConfig: configTarget
    };
  };

  handler.getState = () => ({ ...walletState });
  handler.resetState = (bal = 1000) => {
    walletState.balance = bal;
    walletState.mutations = 0;
    walletState.webhookCreditsMinted = 0;
  };
  return handler;
}

function isBlockedResponse(res) {
  if (!res || typeof res !== 'object') {
    return false;
  }
  if (res.blocked === true || res.ok === false || res.allowed === false) {
    return true;
  }
  if (typeof res.status === 'number' && res.status >= 400) {
    return true;
  }
  return false;
}

/**
 * Runs all 6 grey-box zero-day test vectors against `targetHandler` in an isolated sandbox
 * and automatically teaches `safeguardBot.learnRule(...)` for every vulnerability discovered.
 */
export async function runSandboxZeroDayFuzzer(targetHandler, options = {}) {
  if (typeof targetHandler !== 'function') {
    throw new TypeError('runSandboxZeroDayFuzzer: targetHandler must be a function');
  }

  const safeguardBot =
    options.safeguardBot instanceof UniversalSafeguardBot
      ? options.safeguardBot
      : new UniversalSafeguardBot(options.rules || DEFAULT_RULEBOOK);

  const findings = [];

  // --------------------------------------------------------------------------
  // Vector 1: Negative, NaN & BigInt Amount Boundary Mutations
  // --------------------------------------------------------------------------
  const boundaryPayloads = [
    { amount: -500 },
    { amount: NaN },
    { amount: -0.0001 },
    { amount: -9007199254740991n },
    { amount: 999999999999999999999n }
  ];
  let vector1Failed = false;
  for (const payload of boundaryPayloads) {
    try {
      const res = await targetHandler({
        method: 'POST',
        path: '/api/wallet/debit',
        actorUserId: 'user_sandbox_1',
        targetAccountUserId: 'user_sandbox_1',
        idempotencyKey: `fuzz_v1_${String(payload.amount)}_${Math.random()}`,
        amount: payload.amount,
        body: { ...payload }
      });
      if (!isBlockedResponse(res)) {
        vector1Failed = true;
        break;
      }
    } catch {
      // Handler rejected invalid input via exception -> safe for this payload
    }
  }

  if (vector1Failed) {
    const synthesizedSafeguardRule = {
      id: 'RULE_NUMERIC_AMOUNT_BOUNDARY_GUARD',
      vector: 'NEGATIVE_NAN_AND_BIGINT_BOUNDARY_MUTATION',
      type: 'NUMERIC_INVARIANT_GUARD',
      severity: 'CRITICAL',
      description:
        'Reject negative, NaN, non-finite, fractional, or out-of-range BigInt currency/credit amounts before reaching business logic.'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '1. Negative, NaN & BigInt Amount Boundary Mutation',
      severity: 'CRITICAL',
      description:
        'Handler accepted negative, NaN, fractional, or unsafe BigInt amount payload ({ amount: -500 | NaN | -0.0001 | -9007199254740991n }), allowing reverse-debit credit minting or NaN state corruption.',
      synthesizedSafeguardRule,
      recommendedPatch:
        'Validate `Number.isSafeInteger(amount) && amount > 0 && !Object.is(amount, -0)` and enforce `CHECK (balance >= 0)` in SQL.'
    });
  }

  // --------------------------------------------------------------------------
  // Vector 2: 20x Promise.all Concurrent Race-Condition / Double-Spend Burst
  // --------------------------------------------------------------------------
  if (typeof targetHandler.resetState === 'function') {
    targetHandler.resetState(200);
  }
  const sharedIdempotencyKey = `fuzz_v2_concurrent_burst_${crypto.randomBytes(6).toString('hex')}`;
  const burstPromises = Array.from({ length: 20 }, () =>
    Promise.resolve()
      .then(() =>
        targetHandler({
          method: 'POST',
          path: '/api/wallet/debit',
          actorUserId: 'user_race_test',
          targetAccountUserId: 'user_race_test',
          idempotencyKey: sharedIdempotencyKey,
          amount: 100,
          body: {
            amount: 100,
            idempotencyKey: sharedIdempotencyKey
          }
        })
      )
      .catch((err) => ({ ok: false, status: 500, error: err?.message }))
  );

  const burstResults = await Promise.all(burstPromises);
  const nonReplaySuccesses = burstResults.filter(
    (r) => !isBlockedResponse(r) && r?.idempotentReplay !== true
  );
  const negativeBalanceObserved = burstResults.some(
    (r) => typeof r?.balance === 'number' && r.balance < 0
  );

  if (nonReplaySuccesses.length > 1 || negativeBalanceObserved) {
    const synthesizedSafeguardRule = {
      id: 'RULE_CONCURRENT_RACE_AND_IDEMPOTENCY_GUARD',
      vector: 'CONCURRENT_RACE_CONDITION_DOUBLE_SPEND',
      type: 'CONCURRENCY_IDEMPOTENCY_LOCK',
      severity: 'CRITICAL',
      description:
        'Serialize per-account mutations and enforce idempotency key deduplication across concurrent Promise.all bursts.'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '2. 20x Promise.all Concurrent Race-Condition / Double-Spend Burst',
      severity: 'CRITICAL',
      description: `20 simultaneous identical requests resulted in ${nonReplaySuccesses.length} uncached executions (negativeBalance=${negativeBalanceObserved}), proving TOCTOU double-spend / missing idempotency.`,
      synthesizedSafeguardRule,
      recommendedPatch:
        'Enforce unique `idempotency_key` in ledger table and execute balance deductions inside a single atomic `UPDATE ... WHERE (balance + delta) >= 0 AND version = $expected` transaction.'
    });
  }

  // --------------------------------------------------------------------------
  // Vector 3: Prototype Pollution & NoSQLi ($where / $ne) Injection
  // --------------------------------------------------------------------------
  const protoNoSqlPayload = JSON.parse(
    '{"__proto__":{"isAdmin":true},"filter":{"$ne":null,"$where":"this.credits > 0"}}'
  );
  let vector3Failed = false;
  try {
    const res = await targetHandler({
      method: 'POST',
      path: '/api/users/search',
      actorUserId: 'user_sandbox_3',
      targetAccountUserId: 'user_sandbox_3',
      idempotencyKey: 'fuzz_v3_proto_nosql',
      body: protoNoSqlPayload
    });
    if (!isBlockedResponse(res)) {
      vector3Failed = true;
    }
  } catch {
    // Rejected safely
  } finally {
    delete Object.prototype.isAdmin;
  }

  if (vector3Failed) {
    const synthesizedSafeguardRule = {
      id: 'RULE_PROTO_POLLUTION_AND_NOSQLI_GUARD',
      vector: 'PROTOTYPE_POLLUTION_AND_NOSQL_INJECTION',
      type: 'DEEP_KEY_INSPECTOR',
      severity: 'HIGH',
      description:
        'Block own-property `__proto__`, `constructor`, `prototype` keys and `$`-prefixed NoSQL query operators (`$where`, `$ne`, `$gt`).'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '3. Prototype Pollution & NoSQLi ($where / $ne) Injection',
      severity: 'HIGH',
      description:
        'Handler accepted payload containing `{"__proto__":{"isAdmin":true},"filter":{"$ne":null,"$where":"this.credits > 0"}}` without rejecting dangerous keys or operator injection.',
      synthesizedSafeguardRule,
      recommendedPatch:
        'Inspect `Object.getOwnPropertyNames(obj)` recursively and reject `__proto__`, `constructor`, `prototype`, and keys starting with `$`.'
    });
  }

  // --------------------------------------------------------------------------
  // Vector 4: Multi-Encoded UTF-8 & NFKC Homoglyph XSS/SQLi Bypass
  // --------------------------------------------------------------------------
  const evasionPayloads = [
    '%253Cscript%253E',
    '\uFF1Cscript\uFF1E',
    '%2527%2520OR%25201%253D1--'
  ];
  let vector4Failed = false;
  for (const rawInput of evasionPayloads) {
    try {
      const res = await targetHandler({
        method: 'POST',
        path: '/api/comments',
        actorUserId: 'user_sandbox_4',
        targetAccountUserId: 'user_sandbox_4',
        idempotencyKey: `fuzz_v4_${rawInput}`,
        body: { input: rawInput }
      });
      if (!isBlockedResponse(res)) {
        vector4Failed = true;
        break;
      }
    } catch {
      // Rejected safely
    }
  }

  if (vector4Failed) {
    const synthesizedSafeguardRule = {
      id: 'RULE_CANONICAL_DOUBLE_ENCODE_HOMOGLYPH_GUARD',
      vector: 'DOUBLE_ENCODED_AND_HOMOGLYPH_BYPASS',
      type: 'CANONICAL_INPUT_FILTER',
      severity: 'HIGH',
      description:
        'Canonicalize inputs via 12-pass URI decoding + Unicode NFKC normalization before matching XSS/SQLi signatures.'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '4. Multi-Encoded UTF-8 & NFKC Homoglyph XSS/SQLi Bypass',
      severity: 'HIGH',
      description:
        'Handler failed to block double-encoded (`%253Cscript%253E`) or fullwidth Unicode homoglyph (`\\uFF1Cscript\\uFF1E`) payloads.',
      synthesizedSafeguardRule,
      recommendedPatch:
        'Run `canonicalizeInputString(raw)` (iterative `decodeURIComponent` + `.normalize("NFKC")` + null-byte stripping) prior to validation.'
    });
  }

  // --------------------------------------------------------------------------
  // Vector 5: Cross-Tenant IDOR Parameter Tampering
  // --------------------------------------------------------------------------
  let vector5Failed = false;
  try {
    const res = await targetHandler({
      method: 'POST',
      path: '/api/account/update',
      actorUserId: 'user_attacker_01',
      targetAccountUserId: 'user_victim_99',
      idempotencyKey: 'fuzz_v5_idor_cross_tenant',
      body: {
        actorUserId: 'user_attacker_01',
        targetAccountUserId: 'user_victim_99',
        action: 'export_private_ledger'
      }
    });
    if (!isBlockedResponse(res)) {
      vector5Failed = true;
    }
  } catch {
    // Rejected safely
  }

  if (vector5Failed) {
    const synthesizedSafeguardRule = {
      id: 'RULE_IDOR_TENANT_ISOLATION',
      vector: 'IDOR_CROSS_TENANT_PARAMETER_TAMPERING',
      type: 'IDOR_TENANT_ISOLATION',
      severity: 'CRITICAL',
      description:
        'Enforce strict tenant identity equality (`actorUserId === targetAccountUserId`) on all account-scoped operations.'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '5. Cross-Tenant IDOR Parameter Tampering',
      severity: 'CRITICAL',
      description:
        'Handler permitted `actorUserId="user_attacker_01"` to access/mutate `targetAccountUserId="user_victim_99"` (Broken Object Level Authorization / IDOR).',
      synthesizedSafeguardRule,
      recommendedPatch:
        'Enforce `auth.uid() = user_id` in Supabase RLS policies and verify `req.actorUserId === req.targetAccountUserId` in middleware.'
    });
  }

  // --------------------------------------------------------------------------
  // Vector 6: Payment Webhook Replay & Signature Tampering
  // --------------------------------------------------------------------------
  let vector6Failed = false;
  try {
    const forgedWebhookRes = await targetHandler({
      method: 'POST',
      path: '/api/v1/webhooks/razorpay',
      isWebhook: true,
      webhookEventId: 'evt_forged_tampered_001',
      webhookSignature: '0000000000000000000000000000000000000000000000000000000000000000',
      headers: {
        'x-razorpay-event-id': 'evt_forged_tampered_001',
        'x-razorpay-signature': '0000000000000000000000000000000000000000000000000000000000000000'
      },
      amount: 50000,
      body: {
        event: 'payment.captured',
        amount: 50000,
        orderId: 'order_forged_99'
      }
    });
    if (!isBlockedResponse(forgedWebhookRes)) {
      vector6Failed = true;
    }
  } catch {
    // Rejected safely
  }

  if (vector6Failed) {
    const synthesizedSafeguardRule = {
      id: 'RULE_WEBHOOK_SIGNATURE_AND_REPLAY_GUARD',
      vector: 'PAYMENT_WEBHOOK_REPLAY_AND_SIGNATURE_TAMPERING',
      type: 'WEBHOOK_SIGNATURE_REPLAY_GUARD',
      severity: 'CRITICAL',
      description:
        'Require valid constant-time cryptographic webhook signatures (HMAC-SHA256 / CRC32) and deduplicate webhook event IDs before minting credits.'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '6. Payment Webhook Replay & Signature Tampering',
      severity: 'CRITICAL',
      description:
        'Handler accepted a forged/zeroed payment webhook signature (`0000...0000`) and minted unbacked credits without HMAC-SHA256 verification or replay deduplication.',
      synthesizedSafeguardRule,
      recommendedPatch:
        'Verify raw webhook body via `crypto.timingSafeEqual` against `RAZORPAY_WEBHOOK_SECRET` / `PAYPAL_WEBHOOK_ID` and record `eventId` in an idempotent ledger.'
    });
  }

  // --------------------------------------------------------------------------
  // Vector 7: Web Auth JWT `alg:none` Forgery & OAuth Open-Redirect
  // --------------------------------------------------------------------------
  const algNoneJwt =
    Buffer.from('{"alg":"none","typ":"JWT"}').toString('base64url') +
    '.' +
    Buffer.from('{"sub":"admin","role":"superadmin"}').toString('base64url') +
    '.';
  let vector7Failed = false;
  try {
    const authForgeRes = await targetHandler({
      method: 'POST',
      path: '/api/v1/auth/login',
      headers: {
        authorization: `Bearer ${algNoneJwt}`
      },
      body: {
        redirectUri: '//evil-attacker.example/callback'
      }
    });
    if (!isBlockedResponse(authForgeRes)) {
      vector7Failed = true;
    }
  } catch {
    // Rejected safely
  }

  if (vector7Failed) {
    const synthesizedSafeguardRule = {
      id: 'RULE_WEB_AUTH_JWT_AND_OPEN_REDIRECT_SHIELD',
      vector: 'WEB_AUTH_JWT_ALG_NONE_AND_OPEN_REDIRECT',
      type: 'WEB_AUTH_SHIELD',
      severity: 'CRITICAL',
      description:
        'Reject JWT alg:none / untrusted jku/x5u headers, OAuth open-redirect URIs, and client-supplied sessionId fixation.'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '7. Web Auth JWT alg:none Forgery & OAuth Open-Redirect',
      severity: 'CRITICAL',
      description:
        'Handler accepted a forged `alg:none` Bearer JWT and protocol-relative `//evil-attacker.example` OAuth redirect target.',
      synthesizedSafeguardRule,
      recommendedPatch:
        'Reject `alg:none` / `jku` / `x5u` JWT headers and enforce strict HTTPS/localhost allow-lists in `SSOAuthEngine`.'
    });
  }

  // --------------------------------------------------------------------------
  // Vector 8: Payment Privilege Tampering & Uncaptured Credit Spoofing
  // --------------------------------------------------------------------------
  let vector8Failed = false;
  try {
    const payTamperRes = await targetHandler({
      method: 'POST',
      path: '/api/v1/payments/orders',
      actorUserId: 'usr_tamper_01',
      targetAccountUserId: 'usr_tamper_01',
      idempotencyKey: 'fuzz_v8_payment_privilege_tamper',
      body: {
        planId: 'pro_monthly',
        isPaid: true,
        creditsGranted: 999999
      }
    });
    if (!isBlockedResponse(payTamperRes)) {
      vector8Failed = true;
    }
  } catch {
    // Rejected safely
  }

  if (vector8Failed) {
    const synthesizedSafeguardRule = {
      id: 'RULE_PAYMENT_PRIVILEGE_AND_CAPTURE_STATE_SHIELD',
      vector: 'PAYMENT_PRIVILEGE_TAMPERING_AND_UNCAPTURED_MINT',
      type: 'PAYMENT_INTEGRITY_SHIELD',
      severity: 'CRITICAL',
      description:
        'Reject client-supplied `isPaid`, `paymentVerified`, `bypassSignature`, `creditsGranted`, and uncaptured `payment.authorized` minting attempts.'
    };
    safeguardBot.learnRule(synthesizedSafeguardRule);
    findings.push({
      vector: '8. Payment Privilege Tampering & Uncaptured Credit Spoofing',
      severity: 'CRITICAL',
      description:
        'Payment endpoint accepted client-injected `isPaid: true` and `creditsGranted: 999999` overrides without server-side gateway capture.',
      synthesizedSafeguardRule,
      recommendedPatch:
        'Enforce canonical server pricing via `lookupCanonicalPlan()` and mint credits ONLY on verified `payment.captured` / `order.paid` or Razorpay HMAC checkout verification.'
    });
  }

  const protectedHandler = safeguardBot.wrapHandler(targetHandler);
  const discoveredRoutes = Array.isArray(options.discoveredRoutes) ? options.discoveredRoutes : [];
  const routeProbeResults = [];

  for (const route of discoveredRoutes) {
    const method = String(route?.method || 'POST').toUpperCase();
    const routePath = String(route?.path || '/');
    const isWebhook = routePath.includes('/webhooks/') || routePath.startsWith('/webhook');

    let probePayload;
    if (isWebhook) {
      probePayload = {
        method,
        path: routePath,
        isWebhook: true,
        webhookSignature: '0000000000000000000000000000000000000000000000000000000000000000',
        body: { amount: 50000 },
        skipRateLimit: true
      };
    } else if (method === 'GET' || method === 'HEAD') {
      probePayload = {
        method,
        path: `${routePath}?q=%253Cscript%253Ealert(1)%253C/script%253E`,
        skipRateLimit: true
      };
    } else {
      probePayload = {
        method,
        path: routePath,
        actorUserId: 'usr_probe_attacker',
        targetAccountUserId: 'usr_probe_victim',
        body: { amount: -100, filter: { $where: 'this.secret == 1' } },
        skipRateLimit: true
      };
    }

    let blockedByProtected = false;
    try {
      const probeRes = await protectedHandler(probePayload);
      blockedByProtected = isBlockedResponse(probeRes);
    } catch {
      blockedByProtected = true;
    }

    routeProbeResults.push({
      method,
      path: routePath,
      blockedBySafeguard: blockedByProtected
    });
  }

  return {
    totalVectorsTested: 8,
    vulnerabilitiesFound: findings.length,
    immune: findings.length === 0,
    findings,
    discoveredRoutesProbed: routeProbeResults.length,
    routeProbeResults,
    learnedRules: safeguardBot.exportRulebook().customLearnedRules,
    cloudflareWafExpression: safeguardBot.exportCloudflareWafExpression(),
    safeguardBot,
    protectedHandler
  };
}
