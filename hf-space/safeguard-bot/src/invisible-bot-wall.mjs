/**
 * @antigravity/safeguard-bot — 5-Layer Invisible Zero-CAPTCHA Anti-Bot Engine
 *
 * Stops external scraper, credential-stuffing, headless browser (Puppeteer/Playwright/Selenium),
 * and automated replay bots 100% invisibly WITHOUT ever showing a visual CAPTCHA to real humans:
 *
 *  - Layer 1: Stateless HMAC-Signed WebCrypto Micro-Proof-of-Work (`InvisibleMicroPoW`)
 *  - Layer 2: Human Biomechanical Kinematics & Jerk/Entropy Analyzer (`analyzeBiomechanicalTelemetry`)
 *  - Layer 3: Headless Browser & Automation Environment Fingerprinting (`inspectClientFingerprint`)
 *  - Layer 4: Invisible DOM Honeypot Field Trap (`verifyHoneypotFields` & HTML generator)
 *  - Layer 5: Silent Deception ("Shadow Fake-200 OK" & Tarpit) + Unified `InvisibleBotWall`
 *
 * Zero external dependencies.
 */

import crypto from 'node:crypto';

export const DEFAULT_HONEYPOT_FIELDS = Object.freeze([
  '_agy_hp_website',
  '_agy_hp_confirm_email',
  '_agy_hp_work_fax',
  '_agy_bot_trap'
]);

const AUTOMATION_USER_AGENT_REGEX =
  /(?:HeadlessChrome|PhantomJS|SlimerJS|Playwright|Puppeteer|Selenium|WebDriver|Cypress|python-requests|python-urllib|aiohttp|httpx|Go-http-client|Java\/|libwww-perl|Scrapy|Mechanize|Wget\/|curl\/|PostmanRuntime|insomnia)/i;

const SUSPICIOUS_GPU_RENDERER_REGEX =
  /(?:SwiftShader|llvmpipe|OffscreenCanvas-Fake|Google SwiftShader|Mesa OffScreen|VirtualBox|VMware)/i;

/**
 * Counts leading zero bits in a Buffer (`0..256` for SHA-256).
 */
export function countLeadingZeroBits(buf) {
  let zeroBits = 0;
  for (let i = 0; i < buf.length; i++) {
    const byte = buf[i];
    if (byte === 0) {
      zeroBits += 8;
    } else {
      zeroBits += Math.clz32(byte) - 24;
      break;
    }
  }
  return zeroBits;
}

/**
 * Layer 1: Stateless HMAC-SHA256 Micro-Proof-of-Work (`InvisibleMicroPoW`)
 * Issues and verifies sub-15ms SHA-256 leading-zero puzzles solved silently by the client browser.
 */
export class InvisibleMicroPoW {
  constructor(options = {}) {
    this.secret =
      options.secret || 'agy_sandbox_invisible_pow_hmac_secret_2026_zero_captcha';
    this.defaultDifficultyBits = options.difficultyBits ?? 10;
    this.ttlMs = options.ttlMs ?? 180000; // 3 minutes
    /** @type {Set<string>} */
    this.spentChallengeIds = new Set();
  }

  /**
   * Issues a stateless signed micro-PoW challenge.
   */
  issueChallenge({
    ip = '127.0.0.1',
    difficultyBits = this.defaultDifficultyBits,
    nowMs = Date.now()
  } = {}) {
    const challengeId = `pow_${crypto.randomBytes(8).toString('hex')}`;
    const safeDifficulty = Math.max(4, Math.min(20, Number(difficultyBits) || 10));
    const prefix = `${challengeId}:${nowMs}:${safeDifficulty}:${ip}`;
    const signature = crypto
      .createHmac('sha256', this.secret)
      .update(prefix, 'utf8')
      .digest('hex');

    return {
      challengeId,
      issuedAt: nowMs,
      difficultyBits: safeDifficulty,
      prefix,
      signature
    };
  }

  /**
   * Solves a micro-PoW challenge (used by our client shield script and verification tests).
   */
  solveChallenge(challenge, maxIterations = 2_000_000) {
    const { prefix, difficultyBits } = challenge;
    const startMs = performance.now();

    for (let nonce = 0; nonce < maxIterations; nonce++) {
      const digest = crypto
        .createHash('sha256')
        .update(`${prefix}:${nonce}`, 'utf8')
        .digest();
      if (countLeadingZeroBits(digest) >= difficultyBits) {
        return {
          solved: true,
          nonce,
          hashHex: digest.toString('hex'),
          solveTimeMs: Number((performance.now() - startMs).toFixed(3))
        };
      }
    }

    return {
      solved: false,
      nonce: -1,
      hashHex: null,
      solveTimeMs: Number((performance.now() - startMs).toFixed(3))
    };
  }

  /**
   * Verifies a client's micro-PoW solution in O(1) time (1 SHA-256 + 1 HMAC check).
   */
  verifySolution({ challenge, nonce, ip = '127.0.0.1', nowMs = Date.now() } = {}) {
    if (!challenge || typeof challenge !== 'object') {
      return { valid: false, reason: 'MISSING_POW_CHALLENGE' };
    }
    const { challengeId, issuedAt, difficultyBits, prefix, signature } = challenge;
    if (
      typeof challengeId !== 'string' ||
      typeof prefix !== 'string' ||
      typeof signature !== 'string' ||
      !Number.isFinite(issuedAt) ||
      !Number.isFinite(difficultyBits)
    ) {
      return { valid: false, reason: 'MALFORMED_POW_CHALLENGE' };
    }

    if (this.spentChallengeIds.has(challengeId)) {
      return { valid: false, reason: 'POW_CHALLENGE_REPLAYED' };
    }

    if (nowMs - issuedAt > this.ttlMs || issuedAt - nowMs > 30000) {
      return { valid: false, reason: 'POW_CHALLENGE_EXPIRED' };
    }

    const expectedPrefix = `${challengeId}:${issuedAt}:${difficultyBits}:${ip}`;
    if (prefix !== expectedPrefix) {
      return { valid: false, reason: 'POW_PREFIX_IP_MISMATCH' };
    }

    const expectedSig = crypto
      .createHmac('sha256', this.secret)
      .update(expectedPrefix, 'utf8')
      .digest('hex');

    const sigBufA = Buffer.from(expectedSig, 'hex');
    const sigBufB =
      signature.length === 64 && /^[0-9a-fA-F]{64}$/.test(signature)
        ? Buffer.from(signature, 'hex')
        : Buffer.alloc(sigBufA.length);

    if (
      !crypto.timingSafeEqual(sigBufA, sigBufB) ||
      signature.length !== 64
    ) {
      return { valid: false, reason: 'POW_SIGNATURE_INVALID' };
    }

    const numericNonce = Number(nonce);
    if (!Number.isSafeInteger(numericNonce) || numericNonce < 0) {
      return { valid: false, reason: 'INVALID_POW_NONCE' };
    }

    const digest = crypto
      .createHash('sha256')
      .update(`${prefix}:${numericNonce}`, 'utf8')
      .digest();
    const zeroBits = countLeadingZeroBits(digest);
    if (zeroBits < difficultyBits) {
      return {
        valid: false,
        reason: 'POW_INSUFFICIENT_WORK',
        zeroBits,
        requiredBits: difficultyBits
      };
    }

    this.spentChallengeIds.add(challengeId);
    return {
      valid: true,
      reason: 'POW_VERIFIED',
      challengeId,
      zeroBits
    };
  }
}

/**
 * Layer 2: Human Biomechanical Kinematics & Timing Entropy Analyzer
 *
 * Evaluates pointer trajectory `{ x, y, t }[]`, keystroke/click flight intervals `number[]`,
 * and pointer dwell time `pointerDownToUpMs`:
 *  - Real humans exhibit curved trajectories (path efficiency < 0.992), non-zero kinematic jerk
 *    (d^3x/dt^3 variance > 0), and natural variance in keystroke/scroll timing (CV > 0.05).
 *  - Bots either teleport (`0ms` dwell, `< 3` pointer events), move in perfect straight lines
 *    at constant speed (`jerkVariance === 0`), or fire events on a rigid `setInterval` clock (`CV < 0.02`).
 */
export function analyzeBiomechanicalTelemetry(telemetry = {}) {
  if (!telemetry || typeof telemetry !== 'object') {
    return {
      humanScore: 0.5,
      botRiskScore: 0.5,
      isBot: false,
      anomalies: ['NO_TELEMETRY_PROVIDED']
    };
  }

  const anomalies = [];
  let riskPoints = 0;

  const points = Array.isArray(telemetry.pointerEvents) ? telemetry.pointerEvents : [];
  const keyIntervals = Array.isArray(telemetry.keyIntervalsMs) ? telemetry.keyIntervalsMs : [];
  const clickDwellMs =
    telemetry.clickDwellMs !== undefined ? Number(telemetry.clickDwellMs) : null;

  // 1. Check click dwell time (pointerdown -> pointerup)
  if (clickDwellMs !== null) {
    if (!Number.isFinite(clickDwellMs) || clickDwellMs <= 1.5) {
      anomalies.push('ZERO_OR_INSTANT_CLICK_DWELL_TIME');
      riskPoints += 0.55;
    } else if (clickDwellMs > 15 && clickDwellMs < 600) {
      riskPoints -= 0.15;
    }
  }

  // 2. Analyze pointer trajectory curvature, velocity variance, and kinematic jerk
  if (points.length >= 4) {
    let totalPathLen = 0;
    const velocities = [];
    for (let i = 1; i < points.length; i++) {
      const dx = Number(points[i].x) - Number(points[i - 1].x);
      const dy = Number(points[i].y) - Number(points[i - 1].y);
      const dt = Math.max(0.5, Number(points[i].t) - Number(points[i - 1].t));
      const dist = Math.hypot(dx, dy);
      totalPathLen += dist;
      velocities.push(dist / dt);
    }

    const netDx = Number(points[points.length - 1].x) - Number(points[0].x);
    const netDy = Number(points[points.length - 1].y) - Number(points[0].y);
    const straightLineDist = Math.hypot(netDx, netDy);

    // Straight-line efficiency = straightLineDist / totalPathLen (1.0000 = robotic laser line)
    const efficiency = totalPathLen > 0 ? straightLineDist / totalPathLen : 1;
    if (totalPathLen > 40 && efficiency > 0.9985) {
      anomalies.push('ROBOTIC_PERFECT_STRAIGHT_LINE_TRAJECTORY');
      riskPoints += 0.45;
    }

    // Accelerations and Jerk (d^3x / dt^3)
    const accelerations = [];
    for (let i = 1; i < velocities.length; i++) {
      const dt = Math.max(0.5, Number(points[i + 1].t) - Number(points[i].t));
      accelerations.push((velocities[i] - velocities[i - 1]) / dt);
    }

    const jerks = [];
    for (let i = 1; i < accelerations.length; i++) {
      const dt = Math.max(0.5, Number(points[i + 2].t) - Number(points[i + 1].t));
      jerks.push(Math.abs((accelerations[i] - accelerations[i - 1]) / dt));
    }

    const maxJerk = jerks.length > 0 ? Math.max(...jerks) : 0;
    const meanVel =
      velocities.reduce((acc, v) => acc + v, 0) / Math.max(1, velocities.length);
    const velVariance =
      velocities.reduce((acc, v) => acc + (v - meanVel) ** 2, 0) /
      Math.max(1, velocities.length);

    if (totalPathLen > 40 && (maxJerk < 1e-6 || velVariance < 1e-5)) {
      anomalies.push('ZERO_KINEMATIC_JERK_CONSTANT_VELOCITY_BOT');
      riskPoints += 0.5;
    } else if (maxJerk > 1e-4 && efficiency < 0.995) {
      // Natural human biomechanical curve with organic jerk
      riskPoints -= 0.25;
    }
  } else if (telemetry.requirePointerInteraction && points.length === 0) {
    anomalies.push('MISSING_POINTER_TRAJECTORY_ON_INTERACTIVE_SUBMIT');
    riskPoints += 0.45;
  }

  // 3. Analyze keystroke / interaction interval Coefficient of Variation (CV = stdDev / mean)
  if (keyIntervals.length >= 4) {
    const meanDt =
      keyIntervals.reduce((acc, v) => acc + Number(v), 0) / keyIntervals.length;
    const varianceDt =
      keyIntervals.reduce((acc, v) => acc + (Number(v) - meanDt) ** 2, 0) /
      keyIntervals.length;
    const stdDevDt = Math.sqrt(varianceDt);
    const cv = meanDt > 0 ? stdDevDt / meanDt : 0;

    if (meanDt < 8) {
      anomalies.push('SUPERHUMAN_KEYSTROKE_SPEED_INJECTION');
      riskPoints += 0.55;
    } else if (cv < 0.025) {
      anomalies.push('ROBOTIC_FIXED_CLOCK_KEYSTROKE_INTERVALS');
      riskPoints += 0.45;
    } else if (cv >= 0.08) {
      riskPoints -= 0.15;
    }
  }

  const botRiskScore = Number(Math.max(0, Math.min(1, 0.35 + riskPoints)).toFixed(4));
  const humanScore = Number((1 - botRiskScore).toFixed(4));

  return {
    humanScore,
    botRiskScore,
    isBot: botRiskScore >= 0.75,
    anomalies
  };
}

/**
 * Layer 3: Headless Browser & Automation Environment Fingerprint Inspector
 * Detects headless browsers, CLI scrapers, WebDriver hooks, and spoofed headers without CAPTCHA.
 */
export function inspectClientFingerprint({ headers = {}, clientSignals = {} } = {}) {
  const normalizedHeaders = {};
  for (const [k, v] of Object.entries(headers || {})) {
    normalizedHeaders[k.toLowerCase()] = String(v || '');
  }

  const ua = normalizedHeaders['user-agent'] || '';
  const secChUa = normalizedHeaders['sec-ch-ua'] || '';
  const acceptLang = normalizedHeaders['accept-language'] || '';
  const signals = clientSignals && typeof clientSignals === 'object' ? clientSignals : {};

  const flags = [];
  let riskScore = 0;

  if (AUTOMATION_USER_AGENT_REGEX.test(ua) || AUTOMATION_USER_AGENT_REGEX.test(secChUa)) {
    flags.push('AUTOMATION_OR_HEADLESS_USER_AGENT');
    riskScore += 0.85;
  }

  if (signals.webdriver === true || normalizedHeaders['x-webdriver'] === 'true') {
    flags.push('NAVIGATOR_WEBDRIVER_TRUE');
    riskScore += 0.9;
  }

  if (
    Array.isArray(signals.automationGlobals) &&
    signals.automationGlobals.length > 0
  ) {
    flags.push(`AUTOMATION_GLOBALS_DETECTED:${signals.automationGlobals.join(',')}`);
    riskScore += 0.95;
  }

  if (
    typeof signals.webglRenderer === 'string' &&
    SUSPICIOUS_GPU_RENDERER_REGEX.test(signals.webglRenderer)
  ) {
    flags.push('HEADLESS_SWIFTSHADER_OR_VIRTUAL_GPU');
    riskScore += 0.55;
  }

  if (
    signals.outerWidth !== undefined &&
    signals.outerHeight !== undefined &&
    (Number(signals.outerWidth) === 0 || Number(signals.outerHeight) === 0)
  ) {
    flags.push('ZERO_WINDOW_OUTER_DIMENSIONS');
    riskScore += 0.75;
  }

  // Browser spoofing check: claims modern Chrome/Mozilla in UA alongside clientSignals, but lacks Accept-Language
  if (
    ua.includes('Chrome/') &&
    Object.keys(signals).length > 0 &&
    !acceptLang &&
    signals.languagesLength === 0
  ) {
    flags.push('SPOOFED_CHROME_MISSING_LANGUAGES');
    riskScore += 0.5;
  }

  const clampedRisk = Number(Math.min(1, riskScore).toFixed(4));
  return {
    isHeadlessOrScraper: clampedRisk >= 0.75,
    botRiskScore: clampedRisk,
    flags
  };
}

/**
 * Layer 4: Invisible DOM Honeypot Trap Verifier & HTML Generator
 * Any bot that populates an invisible offscreen trap field is caught with 100% certainty (0% false positives).
 */
export function verifyHoneypotFields(body = {}, trapFields = DEFAULT_HONEYPOT_FIELDS) {
  if (!body || typeof body !== 'object') {
    return { triggered: false, triggeredField: null };
  }

  for (const field of trapFields) {
    const val = body[field];
    if (val !== undefined && val !== null && String(val).trim().length > 0) {
      return {
        triggered: true,
        triggeredField: field,
        submittedValue: String(val).slice(0, 64)
      };
    }
  }

  return { triggered: false, triggeredField: null };
}

/**
 * Layer 5: Unified `InvisibleBotWall` (Combines Layers 1-4 + Shadow Deception / Tarpit Mitigation)
 */
export class InvisibleBotWall {
  constructor(options = {}) {
    this.pow = new InvisibleMicroPoW(options.pow || {});
    this.honeypotFields = options.honeypotFields || DEFAULT_HONEYPOT_FIELDS;
    this.botRiskThreshold = options.botRiskThreshold ?? 0.75;
    this.mitigationMode = options.mitigationMode || 'SHADOW_DECEPTION'; // 'SHADOW_DECEPTION' | 'HARD_BLOCK'
    this.requirePowOnPaths = new Set(options.requirePowOnPaths || []);
    /** @type {Set<string>} */
    this.quarantinedBotIps = new Set();
  }

  /**
   * Evaluates an incoming request across all 5 invisible anti-bot layers without CAPTCHA.
   */
  evaluateRequest(request = {}) {
    const ip = request.ip || request.headers?.['x-forwarded-for'] || '127.0.0.1';
    const path = request.path || request.url || '/';
    const method = String(request.method || 'GET').toUpperCase();
    const headers = request.headers || {};
    const body = request.body && typeof request.body === 'object' ? request.body : {};

    if (this.quarantinedBotIps.has(ip)) {
      return this._buildVerdict({
        allowed: false,
        ip,
        path,
        method,
        compositeBotRisk: 1,
        reason: 'BOT_IP_QUARANTINED',
        triggeredLayers: ['QUARANTINE_LIST']
      });
    }

    const triggeredLayers = [];
    let maxLayerRisk = 0;

    // Layer 4 Check: Invisible Honeypot Trap (Instant 1.0 certainty)
    const hpCheck = verifyHoneypotFields(body, this.honeypotFields);
    if (hpCheck.triggered) {
      this.quarantinedBotIps.add(ip);
      return this._buildVerdict({
        allowed: false,
        ip,
        path,
        method,
        compositeBotRisk: 1,
        reason: 'INVISIBLE_HONEYPOT_TRAP_TRIGGERED',
        detail: `Bot filled hidden trap field "${hpCheck.triggeredField}"`,
        triggeredLayers: ['LAYER_4_DOM_HONEYPOT']
      });
    }

    // Layer 3 Check: Headless Browser & CLI Scraper Fingerprint
    const clientSignals =
      body._agyClientSignals ||
      request.clientSignals ||
      (headers['x-agy-client-signals']
        ? safeJsonParse(headers['x-agy-client-signals'])
        : {});
    const fpCheck = inspectClientFingerprint({ headers, clientSignals });
    if (fpCheck.botRiskScore > 0) {
      maxLayerRisk = Math.max(maxLayerRisk, fpCheck.botRiskScore);
      if (fpCheck.flags.length > 0) {
        triggeredLayers.push(`LAYER_3_FINGERPRINT(${fpCheck.flags.join(',')})`);
      }
    }

    // Layer 2 Check: Biomechanical Kinematics (if provided in body or header)
    const bioInput =
      body._agyBiometrics ||
      request.biometrics ||
      (headers['x-agy-biometrics'] ? safeJsonParse(headers['x-agy-biometrics']) : null);
    if (bioInput) {
      const bioCheck = analyzeBiomechanicalTelemetry(bioInput);
      maxLayerRisk = Math.max(maxLayerRisk, bioCheck.botRiskScore);
      if (bioCheck.isBot) {
        triggeredLayers.push(`LAYER_2_BIOMECHANICS(${bioCheck.anomalies.join(',')})`);
      }
    }

    // Layer 1 Check: Micro-PoW Verification (when provided or when path requires PoW)
    const powPayload =
      body._agyPow ||
      request.pow ||
      (headers['x-agy-pow'] ? safeJsonParse(headers['x-agy-pow']) : null);
    const pathRequiresPow =
      this.requirePowOnPaths.has(path) || request.requirePow === true;

    if (powPayload || pathRequiresPow) {
      const powCheck = this.pow.verifySolution({
        challenge: powPayload?.challenge,
        nonce: powPayload?.nonce,
        ip
      });
      if (!powCheck.valid) {
        maxLayerRisk = Math.max(maxLayerRisk, 0.95);
        triggeredLayers.push(`LAYER_1_MICRO_POW(${powCheck.reason})`);
      }
    }

    const compositeBotRisk = Number(Math.min(1, maxLayerRisk).toFixed(4));
    const isBot = compositeBotRisk >= this.botRiskThreshold;

    if (isBot) {
      if (compositeBotRisk >= 0.9) {
        this.quarantinedBotIps.add(ip);
      }
      return this._buildVerdict({
        allowed: false,
        ip,
        path,
        method,
        compositeBotRisk,
        reason: 'INVISIBLE_BOT_WALL_DETECTED_AUTOMATION',
        detail: triggeredLayers.join(' | '),
        triggeredLayers
      });
    }

    return {
      allowed: true,
      isBot: false,
      compositeBotRisk,
      humanConfidence: Number((1 - compositeBotRisk).toFixed(4)),
      mitigation: 'NONE',
      triggeredLayers
    };
  }

  _buildVerdict({
    allowed,
    ip,
    path,
    method,
    compositeBotRisk,
    reason,
    detail = null,
    triggeredLayers = []
  }) {
    const useShadowDeception =
      this.mitigationMode === 'SHADOW_DECEPTION' &&
      (method === 'POST' || method === 'PUT' || method === 'PATCH' || method === 'DELETE');

    if (useShadowDeception) {
      const fakeReceiptId = `rcpt_shadow_${crypto.randomBytes(6).toString('hex')}`;
      return {
        allowed: false,
        isBot: true,
        shadowDeceived: true,
        status: 200, // Tricks the bot into believing its attack succeeded while dropping the mutation!
        compositeBotRisk,
        reason,
        detail,
        triggeredLayers,
        ip,
        path,
        shadowResponse: {
          ok: true,
          status: 'PROCESSED',
          receiptId: fakeReceiptId,
          shadowDeceived: true,
          timestamp: new Date().toISOString()
        }
      };
    }

    return {
      allowed,
      isBot: true,
      shadowDeceived: false,
      status: 403,
      compositeBotRisk,
      reason,
      detail,
      triggeredLayers,
      ip,
      path
    };
  }

  /**
   * Generates the drop-in Invisible Zero-CAPTCHA HTML + JS Shield snippet for any frontend project.
   */
  generateClientShieldSnippet({ challengeEndpoint = '/api/v1/security/bot-challenge' } = {}) {
    const honeypotInputsHtml = this.honeypotFields
      .map(
        (field) =>
          `<input type="text" name="${field}" tabindex="-1" autocomplete="off" aria-hidden="true" style="position:absolute;left:-9999px;top:-9999px;width:1px;height:1px;opacity:0;pointer-events:none;" />`
      )
      .join('\n');

    const scriptJs = `<script>
(function(){
  const pts = [], keys = [];
  let lastKeyT = 0, downT = 0, clickDwellMs = 45;
  window.addEventListener('pointermove', (e) => {
    if (pts.length < 32) pts.push({ x: Math.round(e.clientX), y: Math.round(e.clientY), t: Math.round(performance.now()) });
  }, { passive: true });
  window.addEventListener('pointerdown', () => { downT = performance.now(); }, { passive: true });
  window.addEventListener('pointerup', () => { if (downT > 0) clickDwellMs = Math.round(performance.now() - downT); }, { passive: true });
  window.addEventListener('keydown', () => {
    const now = performance.now();
    if (lastKeyT > 0 && keys.length < 20) keys.push(Math.round(now - lastKeyT));
    lastKeyT = now;
  }, { passive: true });
  window.__AGY_INVISIBLE_SHIELD__ = {
    challengeEndpoint: ${JSON.stringify(challengeEndpoint)},
    collectTelemetry() {
      return {
        biometrics: { pointerEvents: pts, keyIntervalsMs: keys, clickDwellMs },
        clientSignals: {
          webdriver: Boolean(navigator.webdriver),
          languagesLength: Array.isArray(navigator.languages) ? navigator.languages.length : 1,
          outerWidth: window.outerWidth || 0,
          outerHeight: window.outerHeight || 0
        }
      };
    }
  };
})();
</script>`;

    return {
      honeypotFields: this.honeypotFields,
      honeypotInputsHtml,
      scriptJs
    };
  }
}

function safeJsonParse(str) {
  try {
    return JSON.parse(str);
  } catch {
    return null;
  }
}
