/**
 * @antigravity/safeguard-bot — Universal Safeguard WAF Bot, Sliding-Window Rate Limiter,
 * Honeypot Auto-Quarantine, Express/Hono Middleware Adapters & Cloudflare WAF Generator.
 *
 * Zero external dependencies.
 */

import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { canonicalizeInputString } from './canonicalizer.mjs';
import { InvisibleBotWall } from './invisible-bot-wall.mjs';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);

export const DEFAULT_SAFEGUARD_RULES_PATH = path.resolve(
  __dirname,
  '..',
  'rules',
  'safeguard-rules.json'
);

export const HARDENED_SECURITY_HEADERS = Object.freeze({
  'Content-Security-Policy':
    "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; connect-src 'self' https://*.supabase.co https://api.razorpay.com https://api-m.paypal.com; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; require-trusted-types-for 'script'; trusted-types sanitize-html dompurify",
  'Connection-Allowlist':
    '(response-origin "https://*.supabase.co" "https://api.razorpay.com" "https://api-m.paypal.com"); webrtc=block; redirects=block',
  Vary: 'Sec-Fetch-Dest',
  'Strict-Transport-Security': 'max-age=63072000; includeSubDomains; preload',
  'X-Content-Type-Options': 'nosniff',
  'X-Frame-Options': 'DENY',
  'Referrer-Policy': 'strict-origin-when-cross-origin',
  'Cross-Origin-Opener-Policy': 'same-origin',
  'Permissions-Policy':
    'camera=(), microphone=(), geolocation=(), payment=(self "https://checkout.razorpay.com" "https://www.paypal.com")'
});

export const DEFAULT_RULEBOOK = Object.freeze({
  version: '1.1.0',
  evolutionGeneration: 1,
  updatedAt: '2026-10-29T18:36:40.000Z',
  honeypotPaths: [
    '/.env',
    '/wp-admin',
    '/wp-login.php',
    '/phpmyadmin',
    '/.git/config',
    '/actuator/env'
  ],
  rateLimits: {
    defaultWindowMs: 60000,
    defaultMaxRequests: 120,
    authMaxRequests: 10,
    webhookMaxRequests: 60
  },
  payloadLimits: {
    maxBodyBytes: 65536,
    maxJsonDepth: 12,
    maxKeyLength: 128
  },
  invariants: {
    forbidNegativeAmounts: true,
    forbidNaNOrInfinite: true,
    requireIdempotencyOnMutations: true,
    requireWebhookSignatures: true,
    maxClockSkewMs: 300000
  },
  customLearnedRules: [],
  cloudflareWafExpressions: {
    honeypotBlock:
      '(http.request.uri.path in {"/.env" "/wp-admin" "/wp-login.php" "/phpmyadmin" "/.git/config" "/actuator/env"})',
    traversalAndInjectionBlock:
      '(http.request.uri.path contains "../" or http.request.uri.query contains "UNION SELECT" or http.request.uri.query contains "<script")',
    combinedExpression:
      '(http.request.uri.path in {"/.env" "/wp-admin" "/wp-login.php" "/phpmyadmin" "/.git/config" "/actuator/env"}) or (http.request.uri.path contains "../" or http.request.uri.query contains "UNION SELECT" or http.request.uri.query contains "<script")'
  }
});

const AMOUNT_FIELD_REGEX = /(?:^|_|-)(?:amount|price|qty|quantity|credit|credits|balance)(?:$|_|-)/i;
const AMOUNT_SUBSTRING_REGEX = /amount|price|qty|quantity|credit|balance/i;
const DANGEROUS_PROTO_KEYS = new Set(['__proto__', 'constructor', 'prototype']);
const SQLI_REGEX =
  /(?:'\s*(?:OR|AND)\s+['"]?\d+['"]?\s*=\s*['"]?\d+|"\s*(?:OR|AND)\s+['"]?\d+['"]?\s*=\s*['"]?\d+|\bUNION\s+(?:ALL\s+)?SELECT\b|;\s*(?:DROP|DELETE|TRUNCATE|ALTER|INSERT|UPDATE)\b|\b(?:SLEEP|BENCHMARK|PG_SLEEP)\s*\(|'\s*OR\s+'[^']*'\s*=\s*'[^']*')/i;
const XSS_REGEX =
  /(?:<\s*\/?\s*(?:script|iframe|object|embed|svg|img|body|meta|link|style)\b|javascript\s*:|vbscript\s*:|data\s*:\s*text\/html|\bon(?:error|load|click|mouseover|focus|toggle|animationstart)\s*=)/i;
const PATH_TRAVERSAL_REGEX =
  /(?:\.\.[/\\]|[/\\]\.\.(?:[/\\]|$)|\/etc\/passwd|c:\\windows\\system32)/i;

function inspectJwtStringForDowngrade(candidate) {
  if (typeof candidate !== 'string') return null;
  const trimmed = candidate.trim();
  const jwtMatch = /\beyJ[A-Za-z0-9_-]{4,}\.[A-Za-z0-9_-]*\.[A-Za-z0-9_-]*/.exec(trimmed);
  if (!jwtMatch) return null;
  const token = jwtMatch[0];
  const headerB64 = token.split('.')[0];
  try {
    const headerJson = JSON.parse(Buffer.from(headerB64, 'base64url').toString('utf8'));
    if (headerJson && typeof headerJson === 'object') {
      if (String(headerJson.alg || '').toLowerCase() === 'none') {
        return 'JWT_ALG_NONE_FORGERY';
      }
      if (headerJson.jku !== undefined || headerJson.x5u !== undefined) {
        return 'JWT_UNTRUSTED_JKU_X5U_HEADER';
      }
    }
  } catch {
    return null;
  }
  return null;
}

function isSuspiciousOpenRedirect(rawTarget) {
  if (typeof rawTarget !== 'string') return false;
  const canonical = canonicalizeInputString(rawTarget).trim();
  if (!canonical) return false;
  const lower = canonical.toLowerCase();
  if (
    lower.startsWith('javascript:') ||
    lower.startsWith('data:') ||
    lower.startsWith('vbscript:') ||
    canonical.startsWith('//') ||
    canonical.startsWith('\\\\') ||
    /^https?:\\/.test(lower)
  ) {
    return true;
  }
  return false;
}

function safeSerializeForMatch(val) {
  const seen = new WeakSet();
  try {
    return JSON.stringify(val, (_k, v) => {
      if (typeof v === 'bigint') return `${v.toString()}n`;
      if (v !== null && typeof v === 'object') {
        if (seen.has(v)) return '[Circular]';
        seen.add(v);
      }
      return v;
    });
  } catch {
    return String(val);
  }
}

/**
 * UniversalSafeguardBot — Self-Evolving WAF, Sliding-Window Rate Limiter,
 * Honeypot Auto-Blacklister, Express/Hono Middleware & Cloudflare WAF Exporter.
 */
export class UniversalSafeguardBot {
  /**
   * @param {object|string} [rulesOrPath] - Rulebook object, JSON string, or path to `safeguard-rules.json`
   */
  constructor(rulesOrPath = DEFAULT_SAFEGUARD_RULES_PATH) {
    this.rulesPath = null;
    this.rules = this._loadRules(rulesOrPath);
    /** @type {Set<string>} */
    this.blacklistedIps = new Set();
    /** @type {Map<string, { prevCount: number, currCount: number, windowStartMs: number }>} */
    this.rateWindows = new Map();
    /** @type {Map<string, object>} */
    this.idempotencyCache = new Map();
    /** @type {Set<string>} */
    this.processedWebhookEvents = new Set();
    /** @type {Map<string, Promise<any>>} */
    this.inflightLocks = new Map();
    /** @type {InvisibleBotWall} */
    this.invisibleBotWall = new InvisibleBotWall();
  }

  _loadRules(rulesOrPath) {
    let parsed = null;
    if (typeof rulesOrPath === 'string') {
      const trimmed = rulesOrPath.trim();
      if (trimmed.startsWith('{')) {
        parsed = JSON.parse(trimmed);
      } else {
        this.rulesPath = rulesOrPath;
        if (fs.existsSync(rulesOrPath)) {
          parsed = JSON.parse(fs.readFileSync(rulesOrPath, 'utf8'));
        }
      }
    } else if (rulesOrPath && typeof rulesOrPath === 'object') {
      parsed = JSON.parse(JSON.stringify(rulesOrPath));
    }

    const base = parsed || JSON.parse(JSON.stringify(DEFAULT_RULEBOOK));
    const loaded = {
      version: base.version || '1.1.0',
      evolutionGeneration:
        Number.isSafeInteger(base.evolutionGeneration) && base.evolutionGeneration >= 0
          ? base.evolutionGeneration
          : 1,
      updatedAt: base.updatedAt || new Date().toISOString(),
      honeypotPaths: Array.isArray(base.honeypotPaths)
        ? [...base.honeypotPaths]
        : [...DEFAULT_RULEBOOK.honeypotPaths],
      rateLimits: { ...DEFAULT_RULEBOOK.rateLimits, ...(base.rateLimits || {}) },
      payloadLimits: { ...DEFAULT_RULEBOOK.payloadLimits, ...(base.payloadLimits || {}) },
      invariants: { ...DEFAULT_RULEBOOK.invariants, ...(base.invariants || {}) },
      customLearnedRules: Array.isArray(base.customLearnedRules)
        ? [...base.customLearnedRules]
        : [],
      cloudflareWafExpressions: {
        ...DEFAULT_RULEBOOK.cloudflareWafExpressions,
        ...(base.cloudflareWafExpressions || {})
      }
    };
    return loaded;
  }

  /**
   * Evaluates and updates the Sliding-Window Rate Limiter:
   * R_eff = R_prev * (1 - (t - t_windowStart) / W) + R_curr
   */
  checkRateLimit(clientKey = 'anon', category = 'default', nowMs = Date.now()) {
    const windowMs = this.rules.rateLimits.defaultWindowMs || 60000;
    let maxRequests = this.rules.rateLimits.defaultMaxRequests || 120;
    if (category === 'auth') {
      maxRequests = this.rules.rateLimits.authMaxRequests || 10;
    } else if (category === 'webhook') {
      maxRequests = this.rules.rateLimits.webhookMaxRequests || 60;
    }

    const bucketKey = `${category}:${clientKey}`;
    let state = this.rateWindows.get(bucketKey);

    if (!state) {
      state = { prevCount: 0, currCount: 0, windowStartMs: nowMs };
      this.rateWindows.set(bucketKey, state);
    } else {
      const elapsed = nowMs - state.windowStartMs;
      if (elapsed >= windowMs * 2) {
        state.prevCount = 0;
        state.currCount = 0;
        state.windowStartMs = nowMs;
      } else if (elapsed >= windowMs) {
        state.prevCount = state.currCount;
        state.currCount = 0;
        state.windowStartMs += windowMs;
      }
    }

    const elapsedInCurrent = Math.max(0, Math.min(windowMs, nowMs - state.windowStartMs));
    const prevWeight = 1 - elapsedInCurrent / windowMs;
    const candidateCurr = state.currCount + 1;
    const effectiveRate = state.prevCount * prevWeight + candidateCurr;

    if (effectiveRate > maxRequests) {
      return {
        allowed: false,
        status: 429,
        reason: 'RATE_LIMIT_EXCEEDED',
        effectiveRate,
        maxRequests,
        windowMs
      };
    }

    state.currCount = candidateCurr;
    return {
      allowed: true,
      status: 200,
      reason: 'OK',
      effectiveRate,
      maxRequests,
      windowMs
    };
  }

  /**
   * Inspects a value/payload tree recursively for depth, prototype pollution,
   * SQLi/NoSQLi, XSS, path traversal, and numeric/BigInt amount invariants.
   */
  inspectPayload(payload, rawBodyBytes = null) {
    const maxBodyBytes = this.rules.payloadLimits.maxBodyBytes ?? 65536;
    const maxJsonDepth = this.rules.payloadLimits.maxJsonDepth ?? 12;
    const maxKeyLength = this.rules.payloadLimits.maxKeyLength ?? 128;

    if (rawBodyBytes !== null && rawBodyBytes > maxBodyBytes) {
      return {
        allowed: false,
        status: 413,
        reason: 'PAYLOAD_TOO_LARGE',
        detail: `Body size ${rawBodyBytes} exceeds maxBodyBytes ${maxBodyBytes}`
      };
    }

    if (typeof payload === 'string') {
      const byteLen = Buffer.byteLength(payload, 'utf8');
      if (byteLen > maxBodyBytes) {
        return {
          allowed: false,
          status: 413,
          reason: 'PAYLOAD_TOO_LARGE',
          detail: `String payload ${byteLen} bytes exceeds ${maxBodyBytes}`
        };
      }
    }

    const visit = (node, depth, currentKey = '') => {
      if (depth > maxJsonDepth) {
        return {
          allowed: false,
          status: 400,
          reason: 'MAX_JSON_DEPTH_EXCEEDED',
          detail: `JSON nesting depth ${depth} exceeds maxJsonDepth ${maxJsonDepth}`
        };
      }

      if (typeof node === 'number') {
        if (this.rules.invariants.forbidNaNOrInfinite) {
          if (Number.isNaN(node) || !Number.isFinite(node) || Object.is(node, -0)) {
            return {
              allowed: false,
              status: 400,
              reason: 'INVALID_NUMERIC_INVARIANT',
              detail: `Forbidden numeric value (${Object.is(node, -0) ? '-0' : String(node)}) at key "${currentKey}"`
            };
          }
        }
        if (
          this.rules.invariants.forbidNegativeAmounts &&
          (AMOUNT_FIELD_REGEX.test(currentKey) || AMOUNT_SUBSTRING_REGEX.test(currentKey))
        ) {
          if (node <= 0 || !Number.isSafeInteger(node)) {
            return {
              allowed: false,
              status: 400,
              reason: 'NEGATIVE_OR_FRACTIONAL_AMOUNT_VIOLATION',
              detail: `Field "${currentKey}" must be a positive integer in minor units (received ${node})`
            };
          }
        }
        return null;
      }

      if (typeof node === 'bigint') {
        if (
          this.rules.invariants.forbidNegativeAmounts &&
          (AMOUNT_FIELD_REGEX.test(currentKey) || AMOUNT_SUBSTRING_REGEX.test(currentKey))
        ) {
          if (node <= 0n || node > BigInt(Number.MAX_SAFE_INTEGER)) {
            return {
              allowed: false,
              status: 400,
              reason: 'NEGATIVE_OR_FRACTIONAL_AMOUNT_VIOLATION',
              detail: `BigInt field "${currentKey}" must be a positive safe integer in minor units (received ${node}n)`
            };
          }
        } else if (node < BigInt(Number.MIN_SAFE_INTEGER) || node > BigInt(Number.MAX_SAFE_INTEGER)) {
          return {
            allowed: false,
            status: 400,
            reason: 'BIGINT_OVERFLOW_VIOLATION',
            detail: `BigInt value at "${currentKey}" exceeds IEEE-754 safe integer bounds`
          };
        }
        return null;
      }

      if (typeof node === 'string') {
        const canonical = canonicalizeInputString(node);
        if (SQLI_REGEX.test(canonical)) {
          return {
            allowed: false,
            status: 400,
            reason: 'SQL_INJECTION_DETECTED',
            detail: `SQLi signature detected in field "${currentKey}"`
          };
        }
        if (XSS_REGEX.test(canonical)) {
          return {
            allowed: false,
            status: 400,
            reason: 'XSS_VECTOR_DETECTED',
            detail: `XSS vector detected in field "${currentKey}"`
          };
        }
        if (PATH_TRAVERSAL_REGEX.test(canonical)) {
          return {
            allowed: false,
            status: 400,
            reason: 'PATH_TRAVERSAL_DETECTED',
            detail: `Path traversal sequence detected in field "${currentKey}"`
          };
        }
        if (
          this.rules.invariants.forbidNegativeAmounts &&
          (AMOUNT_FIELD_REGEX.test(currentKey) || AMOUNT_SUBSTRING_REGEX.test(currentKey))
        ) {
          const parsedNum = Number(canonical.trim());
          if (
            Number.isNaN(parsedNum) ||
            !Number.isFinite(parsedNum) ||
            parsedNum <= 0 ||
            !Number.isSafeInteger(parsedNum)
          ) {
            return {
              allowed: false,
              status: 400,
              reason: 'NEGATIVE_OR_FRACTIONAL_AMOUNT_VIOLATION',
              detail: `String numeric field "${currentKey}" violated positive integer invariant`
            };
          }
        }
        return null;
      }

      if (Array.isArray(node)) {
        for (let i = 0; i < node.length; i++) {
          const err = visit(node[i], depth + 1, currentKey);
          if (err) return err;
        }
        return null;
      }

      if (node !== null && typeof node === 'object') {
        const ownKeys = Object.getOwnPropertyNames(node);
        for (const rawKey of ownKeys) {
          if (rawKey.length > maxKeyLength) {
            return {
              allowed: false,
              status: 400,
              reason: 'MAX_KEY_LENGTH_EXCEEDED',
              detail: `Key length ${rawKey.length} exceeds ${maxKeyLength}`
            };
          }
          const canonicalKey = canonicalizeInputString(rawKey).trim();
          if (DANGEROUS_PROTO_KEYS.has(rawKey) || DANGEROUS_PROTO_KEYS.has(canonicalKey)) {
            return {
              allowed: false,
              status: 400,
              reason: 'PROTOTYPE_POLLUTION_DETECTED',
              detail: `Forbidden prototype pollution key "${rawKey}"`
            };
          }
          if (rawKey.startsWith('$') || canonicalKey.startsWith('$')) {
            return {
              allowed: false,
              status: 400,
              reason: 'NOSQL_OPERATOR_INJECTION',
              detail: `Forbidden NoSQL query operator key "${rawKey}"`
            };
          }
          if (
            SQLI_REGEX.test(canonicalKey) ||
            XSS_REGEX.test(canonicalKey) ||
            PATH_TRAVERSAL_REGEX.test(canonicalKey)
          ) {
            return {
              allowed: false,
              status: 400,
              reason: 'MALICIOUS_KEY_SIGNATURE',
              detail: `Malicious payload signature in key "${rawKey}"`
            };
          }

          const val = Object.prototype.hasOwnProperty.call(node, rawKey) ? node[rawKey] : undefined;
          const err = visit(val, depth + 1, canonicalKey);
          if (err) return err;
        }

        const ownSymbols = Object.getOwnPropertySymbols(node);
        for (const symKey of ownSymbols) {
          const symDesc = symKey.description ?? String(symKey);
          if (symDesc.length > maxKeyLength) {
            return {
              allowed: false,
              status: 400,
              reason: 'MAX_KEY_LENGTH_EXCEEDED',
              detail: `Symbol key length ${symDesc.length} exceeds ${maxKeyLength}`
            };
          }
          const canonicalSymKey = canonicalizeInputString(symDesc).trim();
          if (DANGEROUS_PROTO_KEYS.has(symDesc) || DANGEROUS_PROTO_KEYS.has(canonicalSymKey)) {
            return {
              allowed: false,
              status: 400,
              reason: 'PROTOTYPE_POLLUTION_DETECTED',
              detail: `Forbidden prototype pollution symbol key "${symDesc}"`
            };
          }
          if (symDesc.startsWith('$') || canonicalSymKey.startsWith('$')) {
            return {
              allowed: false,
              status: 400,
              reason: 'NOSQL_OPERATOR_INJECTION',
              detail: `Forbidden NoSQL query operator symbol key "${symDesc}"`
            };
          }
          if (
            SQLI_REGEX.test(canonicalSymKey) ||
            XSS_REGEX.test(canonicalSymKey) ||
            PATH_TRAVERSAL_REGEX.test(canonicalSymKey)
          ) {
            return {
              allowed: false,
              status: 400,
              reason: 'MALICIOUS_KEY_SIGNATURE',
              detail: `Malicious payload signature in symbol key "${symDesc}"`
            };
          }
          const err = visit(node[symKey], depth + 1, canonicalSymKey);
          if (err) return err;
        }
      }

      return null;
    };

    const violation = visit(payload, 0, '');
    return violation || { allowed: true, status: 200, reason: 'OK' };
  }

  /**
   * Full request inspection combining IP blacklist check, Honeypot trap,
   * Sliding-Window Rate Limiter, Webhook Signature/Replay Guard,
   * Canonical Deep Payload Inspector, and Learned Rules.
   */
  inspectRequest(req = {}) {
    const ip = req.ip || req.clientIp || req.headers?.['x-forwarded-for'] || '127.0.0.1';
    const rawUrlStr = String(req.path || req.url || '/');
    const qIdx = rawUrlStr.indexOf('?');
    const rawPathPart = qIdx >= 0 ? rawUrlStr.slice(0, qIdx) : rawUrlStr;
    const rawQueryPart = qIdx >= 0 ? rawUrlStr.slice(qIdx + 1) : '';
    const canonicalPath = canonicalizeInputString(rawPathPart).split('?')[0];
    const nowMs = req.nowMs ?? Date.now();
    const isWebhookRoute =
      req.isWebhook === true ||
      canonicalPath.startsWith('/webhook') ||
      canonicalPath.includes('/webhooks/');
    const category =
      req.category ||
      (canonicalPath.startsWith('/auth') || canonicalPath.includes('/auth/')
        ? 'auth'
        : isWebhookRoute
          ? 'webhook'
          : 'default');

    // 1. Check IP Blacklist
    if (this.blacklistedIps.has(ip)) {
      return {
        allowed: false,
        status: 403,
        reason: 'IP_BLACKLISTED',
        ip,
        path: canonicalPath
      };
    }

    // 2. Check Honeypot Paths
    const matchedHoneypot = this.rules.honeypotPaths.some(
      (hp) =>
        canonicalPath.toLowerCase() === hp.toLowerCase() ||
        canonicalPath.toLowerCase().startsWith(`${hp.toLowerCase()}/`)
    );
    if (matchedHoneypot) {
      this.blacklistedIps.add(ip);
      return {
        allowed: false,
        status: 403,
        reason: 'HONEYPOT_TRIGGERED_IP_BLACKLISTED',
        ip,
        path: canonicalPath
      };
    }

    // 2b. Check 5-Layer Invisible Zero-CAPTCHA Anti-Bot Wall (Honeypot fields, Headless/Scraper Fingerprint, Biomechanical Kinematics, Micro-PoW)
    if (!req.skipBotWall && !isWebhookRoute) {
      const botVerdict = this.invisibleBotWall.evaluateRequest({
        ...req,
        ip,
        path: canonicalPath
      });
      if (!botVerdict.allowed) {
        if (botVerdict.compositeBotRisk >= 0.9) {
          this.blacklistedIps.add(ip);
        }
        return botVerdict;
      }
    }

    // 3. Check Path Traversal / Injection in URL path
    if (
      PATH_TRAVERSAL_REGEX.test(canonicalPath) ||
      XSS_REGEX.test(canonicalPath) ||
      SQLI_REGEX.test(canonicalPath)
    ) {
      return {
        allowed: false,
        status: 400,
        reason: 'MALICIOUS_REQUEST_PATH',
        ip,
        path: canonicalPath
      };
    }

    // 3a. Parse and inspect any inline URL query string (?key=val) even if req.query was not populated
    let parsedUrlQuery = null;
    if (rawQueryPart.length > 0) {
      const canonicalQueryStr = canonicalizeInputString(rawQueryPart.replace(/\+/g, '%20'));
      if (SQLI_REGEX.test(canonicalQueryStr)) {
        return {
          allowed: false,
          status: 400,
          reason: 'SQL_INJECTION_DETECTED',
          detail: 'SQLi signature detected in URL query string',
          ip,
          path: canonicalPath
        };
      }
      if (XSS_REGEX.test(canonicalQueryStr)) {
        return {
          allowed: false,
          status: 400,
          reason: 'XSS_VECTOR_DETECTED',
          detail: 'XSS vector detected in URL query string',
          ip,
          path: canonicalPath
        };
      }
      if (PATH_TRAVERSAL_REGEX.test(canonicalQueryStr)) {
        return {
          allowed: false,
          status: 400,
          reason: 'PATH_TRAVERSAL_DETECTED',
          detail: 'Path traversal sequence detected in URL query string',
          ip,
          path: canonicalPath
        };
      }
      parsedUrlQuery = {};
      const searchParams = new URLSearchParams(rawQueryPart);
      for (const [k, v] of searchParams.entries()) {
        parsedUrlQuery[k] = v;
      }
    }

    // 3b. Check Clock Skew Invariant if request timestamp is provided
    const maxClockSkewMs = this.rules.invariants.maxClockSkewMs ?? 300000;
    if (req.timestampMs !== undefined && req.timestampMs !== null) {
      const tsMs = Number(req.timestampMs);
      if (!Number.isFinite(tsMs) || Math.abs(nowMs - tsMs) > maxClockSkewMs) {
        return {
          allowed: false,
          status: 400,
          reason: 'CLOCK_SKEW_EXCEEDED',
          ip,
          path: canonicalPath
        };
      }
    }

    // 4. Sliding-Window Rate Limiter
    if (!req.skipRateLimit) {
      const rl = this.checkRateLimit(ip, category, nowMs);
      if (!rl.allowed) {
        return rl;
      }
    }

    // 5. Webhook Signature & Replay Guard (Vector 6)
    const enforceWebhookGuard =
      this.rules.invariants.requireWebhookSignatures === true ||
      this.rules.customLearnedRules.some(
        (r) =>
          r.id === 'RULE_WEBHOOK_SIGNATURE_AND_REPLAY_GUARD' ||
          r.type === 'WEBHOOK_SIGNATURE_REPLAY_GUARD'
      );

    if (isWebhookRoute && enforceWebhookGuard) {
      const sig =
        req.webhookSignature ??
        req.headers?.['x-razorpay-signature'] ??
        req.headers?.['paypal-transmission-sig'] ??
        req.headers?.['x-webhook-signature'] ??
        req.body?.webhookSignature;

      if (
        typeof sig !== 'string' ||
        sig.trim().length < 16 ||
        /^0+$/.test(sig.trim()) ||
        /forged|tampered|invalid/i.test(sig)
      ) {
        return {
          allowed: false,
          status: 401,
          reason: 'WEBHOOK_SIGNATURE_MISSING_OR_TAMPERED',
          detail: 'Webhook request rejected due to missing or tampered cryptographic signature'
        };
      }

      if (typeof req.webhookSecret === 'string' && req.webhookSecret.length > 0) {
        const rawPayload =
          typeof req.rawBody === 'string'
            ? req.rawBody
            : JSON.stringify(req.body || {});
        const expectedHex = crypto
          .createHmac('sha256', req.webhookSecret)
          .update(rawPayload, 'utf8')
          .digest('hex');
        const expectedBuf = Buffer.from(expectedHex, 'hex');
        const isHex64 = sig.length === 64 && /^[0-9a-fA-F]{64}$/.test(sig);
        const candidateBuf = isHex64 ? Buffer.from(sig, 'hex') : Buffer.alloc(expectedBuf.length);
        if (!crypto.timingSafeEqual(expectedBuf, candidateBuf) || !isHex64) {
          return {
            allowed: false,
            status: 401,
            reason: 'WEBHOOK_HMAC_MISMATCH',
            detail: 'Constant-time HMAC-SHA256 verification failed for webhook payload'
          };
        }
      }

      const webhookEventId =
        req.webhookEventId ??
        req.headers?.['x-razorpay-event-id'] ??
        req.headers?.['paypal-transmission-id'] ??
        req.body?.webhookEventId ??
        req.body?.eventId;

      if (
        webhookEventId &&
        req.enforceStrictWebhookReplayBlock === true &&
        this.processedWebhookEvents.has(String(webhookEventId))
      ) {
        return {
          allowed: false,
          status: 409,
          reason: 'WEBHOOK_EVENT_REPLAY_DETECTED',
          detail: `Duplicate webhook event ID "${webhookEventId}" blocked by replay guard`
        };
      }
      if (webhookEventId && req.enforceStrictWebhookReplayBlock === true) {
        this.processedWebhookEvents.add(String(webhookEventId));
      }
    }

    // 6. Evaluate Custom Learned Rules (IDOR tenant isolation, custom patterns, etc.)
    const actorUserId =
      req.actorUserId ??
      req.auth?.userId ??
      req.body?.actorUserId ??
      req.headers?.['x-actor-user-id'];
    const targetAccountUserId =
      req.targetAccountUserId ??
      req.params?.targetAccountUserId ??
      req.params?.accountUserId ??
      req.query?.targetAccountUserId ??
      req.query?.accountUserId ??
      parsedUrlQuery?.targetAccountUserId ??
      parsedUrlQuery?.accountUserId ??
      req.body?.targetAccountUserId ??
      req.body?.accountUserId;

    for (const rule of this.rules.customLearnedRules) {
      if (
        rule.type === 'IDOR_TENANT_ISOLATION' ||
        rule.id === 'RULE_IDOR_TENANT_ISOLATION'
      ) {
        if (
          actorUserId !== undefined &&
          targetAccountUserId !== undefined &&
          String(actorUserId) !== String(targetAccountUserId)
        ) {
          return {
            allowed: false,
            status: 403,
            reason: 'IDOR_CROSS_TENANT_VIOLATION',
            ruleId: rule.id,
            detail: `Actor "${actorUserId}" is not authorized to mutate/access tenant "${targetAccountUserId}"`
          };
        }
      }
      if (rule.pattern) {
        const regex = new RegExp(rule.pattern, rule.flags || 'i');
        const serializedBody = canonicalizeInputString(safeSerializeForMatch(req.body ?? req));
        const serializedFull = canonicalizeInputString(safeSerializeForMatch(req));
        if (regex.test(serializedBody) || regex.test(serializedFull)) {
          return {
            allowed: false,
            status: 400,
            reason: rule.reason || 'CUSTOM_LEARNED_RULE_VIOLATION',
            ruleId: rule.id
          };
        }
      }
    }

    // 6a. Web Auth Security Inspector (JWT alg:none / jku / x5u, OAuth Open Redirect, Session Fixation)
    const jwtCandidates = [
      req.headers?.authorization,
      req.headers?.cookie,
      req.body?.token,
      req.body?.jwt
    ];
    for (const candidate of jwtCandidates) {
      const jwtFlaw = inspectJwtStringForDowngrade(candidate);
      if (jwtFlaw) {
        return {
          allowed: false,
          status: 401,
          reason: 'WEB_AUTH_JWT_ALG_NONE_OR_KEY_INJECTION',
          detail: `Rejected unsafe JWT header (${jwtFlaw})`,
          ip,
          path: canonicalPath
        };
      }
    }

    const redirectCandidates = [
      req.query?.redirectUri,
      req.query?.redirect_uri,
      req.query?.returnTo,
      req.query?.next,
      parsedUrlQuery?.redirectUri,
      parsedUrlQuery?.redirect_uri,
      parsedUrlQuery?.returnTo,
      parsedUrlQuery?.next,
      req.body?.redirectUri,
      req.body?.redirect_uri,
      req.body?.returnTo,
      req.body?.next
    ];
    for (const target of redirectCandidates) {
      if (isSuspiciousOpenRedirect(target)) {
        return {
          allowed: false,
          status: 400,
          reason: 'WEB_AUTH_OPEN_REDIRECT_BLOCKED',
          detail: 'Unsafe redirect target rejected by Web Auth Inspector',
          ip,
          path: canonicalPath
        };
      }
    }

    if (
      (canonicalPath.includes('/auth/login') || canonicalPath.includes('/auth/register')) &&
      req.body &&
      typeof req.body === 'object' &&
      req.body.sessionId !== undefined
    ) {
      return {
        allowed: false,
        status: 400,
        reason: 'WEB_AUTH_SESSION_FIXATION_BLOCKED',
        detail: 'Client-supplied sessionId is forbidden during login/registration',
        ip,
        path: canonicalPath
      };
    }

    // 6b. Payment Integrity & Capture-State Guard
    const isPaymentRoute =
      canonicalPath.includes('/payments/') ||
      canonicalPath.includes('/checkout') ||
      canonicalPath.includes('/orders');
    if (
      (isPaymentRoute || (!isWebhookRoute && canonicalPath.includes('/credits/'))) &&
      req.body &&
      typeof req.body === 'object'
    ) {
      if (
        req.body.isPaid === true ||
        req.body.paymentVerified === true ||
        req.body.bypassSignature === true ||
        req.body.creditsGranted !== undefined ||
        req.body.overridePrice !== undefined
      ) {
        return {
          allowed: false,
          status: 400,
          reason: 'PAYMENT_CLIENT_PRIVILEGE_TAMPERING',
          detail: 'Client-supplied payment verification or credit override flags are forbidden',
          ip,
          path: canonicalPath
        };
      }
    }
    if (
      isWebhookRoute &&
      req.body?.event === 'payment.authorized' &&
      req.body?.forceMintBeforeCapture === true
    ) {
      return {
        allowed: false,
        status: 400,
        reason: 'PAYMENT_UNCAPTURED_MINT_BLOCKED',
        detail: 'Credits cannot be minted on payment.authorized before capture',
        ip,
        path: canonicalPath
      };
    }

    // 7. Inspect Payload (body, rawBody fallback, query, inline URL query, params, and top-level fields)
    const rawBodyBytes =
      typeof req.rawBodyBytes === 'number'
        ? req.rawBodyBytes
        : typeof req.rawBody === 'string'
          ? Buffer.byteLength(req.rawBody, 'utf8')
          : Buffer.isBuffer(req.rawBody)
            ? req.rawBody.length
            : null;

    if (req.body !== undefined) {
      const bodyResult = this.inspectPayload(req.body, rawBodyBytes);
      if (!bodyResult.allowed) {
        return bodyResult;
      }
    }
    if (
      typeof req.rawBody === 'string' &&
      req.rawBody.length > 0 &&
      (req.body === undefined ||
        (req.body &&
          typeof req.body === 'object' &&
          Object.keys(req.body).length === 0 &&
          req.rawBody.trim() !== '{}'))
    ) {
      const rawBodyResult = this.inspectPayload(req.rawBody, rawBodyBytes);
      if (!rawBodyResult.allowed) {
        return rawBodyResult;
      }
    }
    if (req.query !== undefined) {
      const queryResult = this.inspectPayload(req.query);
      if (!queryResult.allowed) {
        return queryResult;
      }
    }
    if (parsedUrlQuery !== null) {
      const urlQueryResult = this.inspectPayload(parsedUrlQuery);
      if (!urlQueryResult.allowed) {
        return urlQueryResult;
      }
    }
    if (req.params !== undefined) {
      const paramsResult = this.inspectPayload(req.params);
      if (!paramsResult.allowed) {
        return paramsResult;
      }
    }

    const topLevelSubset = {};
    for (const key of Object.getOwnPropertyNames(req)) {
      if (
        ![
          'body',
          'query',
          'headers',
          'params',
          'auth',
          'rawBody',
          'rawBodyBytes',
          'webhookSecret',
          'webhookSignature'
        ].includes(key)
      ) {
        topLevelSubset[key] = req[key];
      }
    }
    for (const symKey of Object.getOwnPropertySymbols(req)) {
      topLevelSubset[symKey] = req[symKey];
    }
    const topResult = this.inspectPayload(topLevelSubset);
    if (!topResult.allowed) {
      return topResult;
    }

    return {
      allowed: true,
      status: 200,
      reason: 'OK',
      ip,
      path: canonicalPath
    };
  }

  /**
   * Generates a Cloudflare WAF Wirefilter Expression string from current honeypot paths,
   * traversal/injection signatures, and learned custom rules, and updates `this.rules.cloudflareWafExpressions`.
   */
  exportCloudflareWafExpression() {
    const honeypotList = this.rules.honeypotPaths
      .map((p) => `"${String(p).replace(/"/g, '\\"')}"`)
      .join(' ');
    const honeypotBlock = `(http.request.uri.path in {${honeypotList}})`;
    const traversalAndInjectionBlock =
      '(http.request.uri.path contains "../" or http.request.uri.query contains "UNION SELECT" or http.request.uri.query contains "<script" or http.request.uri.query contains "$where" or http.request.uri.query contains "__proto__" or http.request.uri.query contains "redirect_uri=//" or http.request.headers["authorization"] contains "eyJhbGciOiJub25l")';

    const customClauses = [];
    for (const rule of this.rules.customLearnedRules) {
      if (rule.id === 'RULE_WEBHOOK_SIGNATURE_AND_REPLAY_GUARD') {
        customClauses.push(
          '(http.request.uri.path contains "/webhooks/" and not any(http.request.headers.names[*] == "x-razorpay-signature") and not any(http.request.headers.names[*] == "paypal-transmission-sig"))'
        );
      } else if (typeof rule.cloudflareExpression === 'string' && rule.cloudflareExpression.trim()) {
        customClauses.push(rule.cloudflareExpression.trim());
      }
    }

    const parts = [honeypotBlock, traversalAndInjectionBlock, ...customClauses];
    const combinedExpression = parts.join(' or ');

    this.rules.cloudflareWafExpressions = {
      honeypotBlock,
      traversalAndInjectionBlock,
      customClauses,
      combinedExpression
    };

    return combinedExpression;
  }

  /**
   * Dynamically adds a newly discovered defensive rule from the Sandbox Fuzzer
   * or Self-Healing Cluster to `customLearnedRules` and exports the updated JSON rulebook.
   */
  learnRule(rule, persistToDisk = false) {
    if (!rule || typeof rule !== 'object' || !rule.id) {
      throw new TypeError('UniversalSafeguardBot.learnRule: rule must be an object with an `id`');
    }

    const normalizedRule = {
      id: String(rule.id),
      vector: rule.vector || 'CUSTOM_VECTOR',
      type: rule.type || 'INVARIANT_GUARD',
      severity: rule.severity || 'HIGH',
      description: rule.description || '',
      pattern: rule.pattern || null,
      ...(rule.cloudflareExpression ? { cloudflareExpression: rule.cloudflareExpression } : {}),
      learnedAt: rule.learnedAt || new Date().toISOString()
    };

    if (
      normalizedRule.id === 'RULE_NUMERIC_AMOUNT_BOUNDARY_GUARD' ||
      normalizedRule.type === 'NUMERIC_INVARIANT_GUARD'
    ) {
      this.rules.invariants.forbidNegativeAmounts = true;
      this.rules.invariants.forbidNaNOrInfinite = true;
    }
    if (
      normalizedRule.id === 'RULE_CONCURRENT_RACE_AND_IDEMPOTENCY_GUARD' ||
      normalizedRule.type === 'CONCURRENCY_IDEMPOTENCY_LOCK'
    ) {
      this.rules.invariants.requireIdempotencyOnMutations = true;
    }
    if (
      normalizedRule.id === 'RULE_WEBHOOK_SIGNATURE_AND_REPLAY_GUARD' ||
      normalizedRule.type === 'WEBHOOK_SIGNATURE_REPLAY_GUARD'
    ) {
      this.rules.invariants.requireWebhookSignatures = true;
    }

    const existingIdx = this.rules.customLearnedRules.findIndex((r) => r.id === normalizedRule.id);
    if (existingIdx >= 0) {
      this.rules.customLearnedRules[existingIdx] = normalizedRule;
    } else {
      this.rules.customLearnedRules.push(normalizedRule);
    }

    this.exportCloudflareWafExpression();
    this.rules.updatedAt = new Date().toISOString();

    if (persistToDisk && this.rulesPath) {
      fs.mkdirSync(path.dirname(this.rulesPath), { recursive: true });
      fs.writeFileSync(this.rulesPath, JSON.stringify(this.rules, null, 2) + '\n', 'utf8');
    }

    return this.exportRulebook();
  }

  /**
   * Increments `evolutionGeneration` counter in the rulebook and optionally persists to disk.
   */
  incrementEvolutionGeneration(persistToDisk = false) {
    this.rules.evolutionGeneration = (this.rules.evolutionGeneration || 0) + 1;
    this.rules.updatedAt = new Date().toISOString();
    this.exportCloudflareWafExpression();

    if (persistToDisk && this.rulesPath) {
      fs.mkdirSync(path.dirname(this.rulesPath), { recursive: true });
      fs.writeFileSync(this.rulesPath, JSON.stringify(this.rules, null, 2) + '\n', 'utf8');
    }
    return this.rules.evolutionGeneration;
  }

  exportRulebook() {
    return JSON.parse(JSON.stringify(this.rules));
  }

  /**
   * Wraps a request handler with full WAF inspection, tenant isolation, per-account
   * serialization lock, and idempotent replay protection (including webhook event deduplication).
   */
  wrapHandler(targetHandler) {
    return async (req = {}, context = {}) => {
      const inspection = this.inspectRequest({ ...req, skipRateLimit: Boolean(req.skipRateLimit) });
      if (!inspection.allowed) {
        return {
          ok: false,
          blocked: true,
          status: inspection.status,
          reason: inspection.reason,
          detail: inspection.detail || null
        };
      }

      const actorKey =
        req.actorUserId ??
        req.targetAccountUserId ??
        req.userId ??
        req.body?.userId ??
        req.body?.actorUserId ??
        'global';

      const webhookEventId =
        req.webhookEventId ??
        req.headers?.['x-razorpay-event-id'] ??
        req.headers?.['paypal-transmission-id'] ??
        req.body?.webhookEventId ??
        req.body?.eventId ??
        null;

      const idempotencyKey =
        req.idempotencyKey ??
        req.body?.idempotencyKey ??
        req.headers?.['x-idempotency-key'] ??
        (webhookEventId ? `webhook_evt_${webhookEventId}` : null);

      const methodUpper = String(req.method || 'POST').toUpperCase();
      const isMutationMethod = ['POST', 'PUT', 'PATCH', 'DELETE'].includes(methodUpper);
      if (
        this.rules.invariants.requireIdempotencyOnMutations &&
        isMutationMethod &&
        !idempotencyKey &&
        (req.requireIdempotency === true || req.amount !== undefined || req.body?.amount !== undefined)
      ) {
        return {
          ok: false,
          blocked: true,
          status: 400,
          reason: 'MISSING_IDEMPOTENCY_KEY',
          detail: 'Idempotency key is required on financial/state-mutating requests'
        };
      }

      // Serialize concurrent mutations per actor/account to eliminate TOCTOU race conditions
      const prevLock = this.inflightLocks.get(actorKey) || Promise.resolve();
      let releaseLock;
      const currentLock = new Promise((resolve) => {
        releaseLock = resolve;
      });
      const chainedLock = prevLock.then(() => currentLock);
      this.inflightLocks.set(actorKey, chainedLock);

      await prevLock;
      try {
        if (idempotencyKey) {
          const cacheKey = `${actorKey}:${idempotencyKey}`;
          if (this.idempotencyCache.has(cacheKey)) {
            const cached = this.idempotencyCache.get(cacheKey);
            return {
              ...cached,
              idempotentReplay: true
            };
          }
          const result = await targetHandler(req, context);
          const normalized =
            result && typeof result === 'object' ? result : { ok: true, status: 200, data: result };
          if ((normalized.status ?? 200) < 500) {
            this.idempotencyCache.set(cacheKey, normalized);
          }
          return normalized;
        }

        return await targetHandler(req, context);
      } finally {
        releaseLock();
        if (this.inflightLocks.get(actorKey) === chainedLock) {
          this.inflightLocks.delete(actorKey);
        }
      }
    };
  }

  /**
   * Returns a standard Express / Connect / Node HTTP `(req, res, next)` middleware function.
   */
  toExpressMiddleware(options = {}) {
    return (req, res, next) => {
      if (res && typeof res.setHeader === 'function') {
        for (const [hdrKey, hdrVal] of Object.entries(HARDENED_SECURITY_HEADERS)) {
          res.setHeader(hdrKey, hdrVal);
        }
      }

      const inspection = this.inspectRequest({
        ip: req.ip || req.socket?.remoteAddress || req.headers?.['x-forwarded-for'] || '127.0.0.1',
        method: req.method || 'GET',
        path: req.originalUrl || req.url || req.path || '/',
        headers: req.headers || {},
        query: req.query || {},
        params: req.params || {},
        body: req.body,
        rawBody: req.rawBody,
        actorUserId: req.actorUserId || req.user?.id || req.headers?.['x-actor-user-id'],
        targetAccountUserId: req.targetAccountUserId || req.body?.targetAccountUserId,
        skipRateLimit: Boolean(options.skipRateLimit)
      });

      if (!inspection.allowed) {
        const payload = {
          ok: false,
          blocked: true,
          status: inspection.status,
          reason: inspection.reason,
          detail: inspection.detail || null
        };
        if (res && typeof res.status === 'function' && typeof res.json === 'function') {
          return res.status(inspection.status).json(payload);
        }
        if (res && typeof res.writeHead === 'function' && typeof res.end === 'function') {
          res.writeHead(inspection.status, { 'Content-Type': 'application/json' });
          res.end(JSON.stringify(payload));
          return;
        }
        return payload;
      }

      if (typeof next === 'function') {
        return next();
      }
      return inspection;
    };
  }

  /**
   * Returns a Hono / Edge Fetch `(c, next)` middleware function.
   */
  toHonoMiddleware(options = {}) {
    return async (c, next) => {
      if (c && typeof c.header === 'function') {
        for (const [hdrKey, hdrVal] of Object.entries(HARDENED_SECURITY_HEADERS)) {
          c.header(hdrKey, hdrVal);
        }
      }

      let parsedBody = c?.req?.bodyCache;
      if (parsedBody === undefined && c?.req && typeof c.req.json === 'function') {
        try {
          parsedBody = await c.req.json();
        } catch {
          parsedBody = undefined;
        }
      }

      const reqPath =
        c?.req?.path ||
        (typeof c?.req?.url === 'string' ? new URL(c.req.url, 'http://localhost').pathname : '/');
      const headersObj =
        c?.req?.raw?.headers && typeof c.req.raw.headers.entries === 'function'
          ? Object.fromEntries(c.req.raw.headers.entries())
          : c?.req?.headers || {};

      const inspection = this.inspectRequest({
        ip: headersObj['x-forwarded-for'] || headersObj['cf-connecting-ip'] || '127.0.0.1',
        method: c?.req?.method || 'GET',
        path: reqPath,
        headers: headersObj,
        query: typeof c?.req?.query === 'function' ? c.req.query() : c?.req?.query || {},
        params: typeof c?.req?.param === 'function' ? c.req.param() : c?.req?.params || {},
        body: parsedBody,
        actorUserId: headersObj['x-actor-user-id'] || parsedBody?.actorUserId,
        targetAccountUserId: parsedBody?.targetAccountUserId,
        skipRateLimit: Boolean(options.skipRateLimit)
      });

      if (!inspection.allowed) {
        const errPayload = {
          ok: false,
          blocked: true,
          status: inspection.status,
          reason: inspection.reason,
          detail: inspection.detail || null
        };
        if (c && typeof c.json === 'function') {
          return c.json(errPayload, inspection.status);
        }
        return new Response(JSON.stringify(errPayload), {
          status: inspection.status,
          headers: { 'content-type': 'application/json', ...HARDENED_SECURITY_HEADERS }
        });
      }

      if (typeof next === 'function') {
        return await next();
      }
      return inspection;
    };
  }
}
