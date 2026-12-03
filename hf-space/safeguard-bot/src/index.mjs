/**
 * @antigravity/safeguard-bot — Unified Barrel Export
 */

export {
  canonicalizeInputString,
  computeShannonEntropy,
  scanCodeForSecretsAndSinks
} from './canonicalizer.mjs';

export {
  InvisibleBotWall,
  InvisibleMicroPoW,
  analyzeBiomechanicalTelemetry,
  inspectClientFingerprint,
  verifyHoneypotFields,
  countLeadingZeroBits,
  DEFAULT_HONEYPOT_FIELDS
} from './invisible-bot-wall.mjs';

export {
  UniversalSafeguardBot,
  HARDENED_SECURITY_HEADERS,
  DEFAULT_SAFEGUARD_RULES_PATH,
  DEFAULT_RULEBOOK
} from './waf-middleware.mjs';

export {
  SelfHealingStateCluster,
  MovingTargetKeyRotator
} from './self-healing-cluster.mjs';

export {
  createVulnerableReferenceHandler,
  runSandboxZeroDayFuzzer
} from './sandbox-fuzzer.mjs';

export {
  discoverWorkspaceSourceFiles,
  runDailyTrainer
} from './daily-trainer.mjs';
