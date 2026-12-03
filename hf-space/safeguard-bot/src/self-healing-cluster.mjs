/**
 * @antigravity/safeguard-bot — Autonomous Self-Healing State Cluster (Merkle Snapshots,
 * Conservation-Law Invariant Tripwires, < 1ms CoW Rollback, Virtual Patch Synthesis,
 * Route Airlock) & MovingTargetKeyRotator (HKDF-SHA256 Ephemeral Epoch Key Rotation).
 *
 * Zero external dependencies.
 */

import crypto from 'node:crypto';
import { canonicalizeInputString } from './canonicalizer.mjs';
import { UniversalSafeguardBot, DEFAULT_RULEBOOK } from './waf-middleware.mjs';

const DANGEROUS_PROTO_KEYS = new Set(['__proto__', 'constructor', 'prototype']);
const RESERVED_CLUSTER_KEYS = new Set([
  'accounts',
  'balances',
  'wallets',
  'treasuryBalance',
  'treasury',
  'resources',
  'totalSupply',
  'version'
]);

function escapeRegExpLiteral(str) {
  return String(str).replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
}

function isValidBalanceInteger(val) {
  return (
    typeof val === 'number' &&
    !Number.isNaN(val) &&
    Number.isFinite(val) &&
    !Object.is(val, -0) &&
    Number.isSafeInteger(val) &&
    val >= 0
  );
}

function extractNumericBalance(entry) {
  if (typeof entry === 'number') {
    return entry;
  }
  if (
    entry &&
    typeof entry === 'object' &&
    !Array.isArray(entry) &&
    Object.prototype.hasOwnProperty.call(entry, 'balance')
  ) {
    const desc = Object.getOwnPropertyDescriptor(entry, 'balance');
    if (desc && (desc.get || desc.set)) {
      return NaN;
    }
    return entry.balance;
  }
  return entry;
}

function deepCloneStateValue(val, seen = new WeakMap()) {
  if (val === null || typeof val !== 'object') {
    return val;
  }
  if (seen.has(val)) {
    throw new TypeError('Circular reference detected in state value');
  }
  if (val instanceof Date) {
    return new Date(val.getTime());
  }
  if (Array.isArray(val)) {
    const arrCopy = [];
    seen.set(val, arrCopy);
    for (let i = 0; i < val.length; i++) {
      arrCopy[i] = deepCloneStateValue(val[i], seen);
    }
    return arrCopy;
  }
  const objCopy = {};
  seen.set(val, objCopy);
  for (const key of Object.getOwnPropertyNames(val)) {
    if (DANGEROUS_PROTO_KEYS.has(key)) continue;
    const desc = Object.getOwnPropertyDescriptor(val, key);
    if (desc && (desc.get || desc.set)) {
      throw new TypeError(`Accessor getter/setter forbidden on state key "${key}"`);
    }
    objCopy[key] = deepCloneStateValue(val[key], seen);
  }
  return objCopy;
}

function canonicalMerkleSerialize(val, seen = new WeakSet()) {
  if (val === null) return 'null';
  if (val === undefined) return 'undefined';
  if (typeof val === 'bigint') return JSON.stringify(`${val.toString()}n`);
  if (typeof val === 'number') {
    if (Number.isNaN(val)) return '"NaN"';
    if (!Number.isFinite(val)) return JSON.stringify(String(val));
    if (Object.is(val, -0)) return '"-0"';
    return JSON.stringify(val);
  }
  if (typeof val !== 'object') {
    return JSON.stringify(val);
  }
  if (seen.has(val)) {
    return '"[Circular]"';
  }
  seen.add(val);
  if (Array.isArray(val)) {
    const items = val.map((item) => canonicalMerkleSerialize(item, seen));
    seen.delete(val);
    return `[${items.join(',')}]`;
  }
  const sortedKeys = Object.keys(val).sort();
  const pairs = [];
  for (const k of sortedKeys) {
    pairs.push(`${JSON.stringify(k)}:${canonicalMerkleSerialize(val[k], seen)}`);
  }
  seen.delete(val);
  return `{${pairs.join(',')}}`;
}

function inspectStateSubtreeIntegrity(node, pathLabel = 'resources', seen = new WeakSet()) {
  if (node === null || node === undefined) return null;
  if (typeof node === 'number') {
    if (Number.isNaN(node) || !Number.isFinite(node) || Object.is(node, -0)) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_NAN_OR_INFINITE_BALANCE',
        detail: `Invalid numeric value (${Object.is(node, -0) ? '-0' : String(node)}) at ${pathLabel}`
      };
    }
    return null;
  }
  if (typeof node === 'function' || typeof node === 'symbol') {
    return {
      valid: false,
      reason: 'INVARIANT_VIOLATION_CORRUPTED_STATE_STRUCTURE',
      detail: `Forbidden ${typeof node} value injected at ${pathLabel}`
    };
  }
  if (typeof node !== 'object') {
    return null;
  }
  if (seen.has(node)) {
    return {
      valid: false,
      reason: 'INVARIANT_VIOLATION_CORRUPTED_STATE_STRUCTURE',
      detail: `Circular reference injected at ${pathLabel}`
    };
  }
  if (Object.getOwnPropertySymbols(node).length > 0) {
    return {
      valid: false,
      reason: 'INVARIANT_VIOLATION_SYMBOL_ACCOUNT_INJECTION',
      detail: `Unauthorized Symbol property injected at ${pathLabel}`
    };
  }
  seen.add(node);
  if (Array.isArray(node)) {
    for (let i = 0; i < node.length; i++) {
      const err = inspectStateSubtreeIntegrity(node[i], `${pathLabel}[${i}]`, seen);
      if (err) return err;
    }
    seen.delete(node);
    return null;
  }
  for (const key of Object.getOwnPropertyNames(node)) {
    if (DANGEROUS_PROTO_KEYS.has(key)) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_PROTOTYPE_POLLUTION',
        detail: `Forbidden prototype key "${key}" injected at ${pathLabel}`
      };
    }
    const desc = Object.getOwnPropertyDescriptor(node, key);
    if (desc && (desc.get || desc.set)) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_CORRUPTED_STATE_STRUCTURE',
        detail: `Forbidden getter/setter accessor on "${key}" at ${pathLabel}`
      };
    }
    const err = inspectStateSubtreeIntegrity(node[key], `${pathLabel}.${key}`, seen);
    if (err) return err;
  }
  seen.delete(node);
  return null;
}

function attachStateConvenienceGetters(stateObj) {
  if (!stateObj || typeof stateObj !== 'object') return stateObj;
  if (!Object.prototype.hasOwnProperty.call(stateObj, 'balances')) {
    Object.defineProperty(stateObj, 'balances', {
      get: () => stateObj.accounts,
      enumerable: false,
      configurable: true
    });
  }
  if (!Object.prototype.hasOwnProperty.call(stateObj, 'wallets')) {
    Object.defineProperty(stateObj, 'wallets', {
      get: () => stateObj.accounts,
      enumerable: false,
      configurable: true
    });
  }
  if (!Object.prototype.hasOwnProperty.call(stateObj, 'treasury')) {
    Object.defineProperty(stateObj, 'treasury', {
      get: () => stateObj.treasuryBalance,
      set: (v) => {
        stateObj.treasuryBalance = v;
      },
      enumerable: false,
      configurable: true
    });
  }
  if (stateObj.accounts && typeof stateObj.accounts === 'object') {
    for (const accKey of Object.keys(stateObj.accounts)) {
      if (
        !RESERVED_CLUSTER_KEYS.has(accKey) &&
        !Object.prototype.hasOwnProperty.call(stateObj, accKey)
      ) {
        Object.defineProperty(stateObj, accKey, {
          get: () => stateObj.accounts[accKey],
          set: (v) => {
            stateObj.accounts[accKey] = v;
          },
          enumerable: false,
          configurable: true
        });
      }
    }
  }
  return stateObj;
}

function createDraftStateProxy(rawDraftState) {
  attachStateConvenienceGetters(rawDraftState);
  return new Proxy(rawDraftState, {
    get(target, prop, receiver) {
      if (prop === '__rawDraftState') return target;
      if (prop === 'balances' || prop === 'wallets') return target.accounts;
      if (prop === 'treasury') return target.treasuryBalance;
      if (typeof prop === 'string' && !RESERVED_CLUSTER_KEYS.has(prop) && !(prop in target)) {
        if (target.accounts && prop in target.accounts) {
          return target.accounts[prop];
        }
      }
      return Reflect.get(target, prop, receiver);
    },
    set(target, prop, value, receiver) {
      if (prop === 'treasury') {
        target.treasuryBalance = value;
        return true;
      }
      if (prop === 'balances' || prop === 'wallets') {
        target.accounts = value;
        return true;
      }
      if (
        typeof prop === 'string' &&
        !RESERVED_CLUSTER_KEYS.has(prop) &&
        target.accounts &&
        typeof target.accounts === 'object' &&
        (prop in target.accounts || !(prop in target))
      ) {
        target.accounts[prop] = value;
        return true;
      }
      return Reflect.set(target, prop, value, receiver);
    }
  });
}

function createDualSyncAsyncReceipt(plainReceipt) {
  const hybrid = { ...plainReceipt };
  Object.defineProperty(hybrid, 'then', {
    value(onFulfilled, onRejected) {
      return Promise.resolve({ ...plainReceipt }).then(onFulfilled, onRejected);
    },
    enumerable: false,
    configurable: true
  });
  return hybrid;
}

/**
 * SelfHealingStateCluster — Autonomous Self-Healing State Machine with
 * Copy-on-Write Cryptographic State Snapshots, SHA-256 Binary Merkle State Digest,
 * Conservation-Law Invariant Tripwire (sum(UserBalances) + TreasuryBalance === TotalSupply),
 * Sub-Millisecond Rollback, Virtual Patch Synthesis, and Route Circuit Airlock.
 */
export class SelfHealingStateCluster {
  /**
   * @param {object} [initialState={}] - `{ accounts: { ... }, treasuryBalance: 0, resources: { ... } }` or flat account map
   * @param {object|number} [options={}] - Options or numeric `treasuryBalance`
   */
  constructor(initialState = {}, options = {}) {
    if (initialState === null || typeof initialState !== 'object' || Array.isArray(initialState)) {
      throw new TypeError('SelfHealingStateCluster: initialState must be a non-null plain object');
    }

    const opts = typeof options === 'number' ? { treasuryBalance: options } : options || {};
    const rawAccounts =
      initialState.accounts || initialState.balances || initialState.wallets || null;

    const accounts = {};
    if (rawAccounts && typeof rawAccounts === 'object' && !Array.isArray(rawAccounts)) {
      for (const [k, v] of Object.entries(rawAccounts)) {
        const bal = extractNumericBalance(v);
        if (!isValidBalanceInteger(bal)) {
          throw new RangeError(
            `SelfHealingStateCluster: account "${k}" initial balance must be a non-negative safe integer`
          );
        }
        accounts[k] =
          typeof v === 'object' && v !== null ? { ...deepCloneStateValue(v), balance: bal } : bal;
      }
    } else {
      for (const [k, v] of Object.entries(initialState)) {
        if (RESERVED_CLUSTER_KEYS.has(k)) continue;
        const bal = extractNumericBalance(v);
        if (!isValidBalanceInteger(bal)) {
          throw new RangeError(
            `SelfHealingStateCluster: account "${k}" initial balance must be a non-negative safe integer`
          );
        }
        accounts[k] =
          typeof v === 'object' && v !== null ? { ...deepCloneStateValue(v), balance: bal } : bal;
      }
    }

    const treasuryBalance =
      opts.treasuryBalance ??
      opts.treasury ??
      initialState.treasuryBalance ??
      initialState.treasury ??
      0;

    if (!isValidBalanceInteger(treasuryBalance)) {
      throw new RangeError(
        'SelfHealingStateCluster: treasuryBalance must be a non-negative safe integer'
      );
    }

    if (
      initialState.resources !== undefined &&
      (initialState.resources === null ||
        typeof initialState.resources !== 'object' ||
        Array.isArray(initialState.resources))
    ) {
      throw new TypeError('SelfHealingStateCluster: resources must be a non-null plain object');
    }

    const resources =
      initialState.resources && typeof initialState.resources === 'object'
        ? deepCloneStateValue(initialState.resources)
        : {};

    const resourceIntegrityErr = inspectStateSubtreeIntegrity(resources, 'resources');
    if (resourceIntegrityErr) {
      throw new RangeError(`SelfHealingStateCluster: ${resourceIntegrityErr.detail}`);
    }

    this.state = attachStateConvenienceGetters({
      accounts,
      treasuryBalance,
      resources,
      version:
        Number.isSafeInteger(initialState.version) && initialState.version > 0
          ? initialState.version
          : 1
    });

    this.initialTotalSupplyBigInt = this._computeTotalSupplyBigInt(this.state);
    this.totalSupply = Number(this.initialTotalSupplyBigInt);

    this.safeguardBot =
      opts.safeguardBot instanceof UniversalSafeguardBot
        ? opts.safeguardBot
        : new UniversalSafeguardBot(opts.rules || DEFAULT_RULEBOOK);

    /** @type {Set<string>} */
    this.airlockedRoutes = new Set();
    /** @type {Array<object>} */
    this.incidentHistory = [];
    this._mutex = Promise.resolve();
    this._activeAsyncCount = 0;
  }

  _cloneState(srcState = this.state) {
    const raw = srcState?.__rawDraftState || srcState;
    const clonedAccounts = {};
    if (raw.accounts && typeof raw.accounts === 'object' && !Array.isArray(raw.accounts)) {
      for (const key of Object.getOwnPropertyNames(raw.accounts)) {
        const val = raw.accounts[key];
        clonedAccounts[key] =
          val !== null && typeof val === 'object' ? deepCloneStateValue(val) : val;
      }
    }
    const clonedResources =
      raw.resources && typeof raw.resources === 'object' && !Array.isArray(raw.resources)
        ? deepCloneStateValue(raw.resources)
        : {};

    return attachStateConvenienceGetters({
      accounts: clonedAccounts,
      treasuryBalance: raw.treasuryBalance,
      resources: clonedResources,
      version: raw.version ?? 1
    });
  }

  getStateSnapshot() {
    return this._cloneState(this.state);
  }

  _computeTotalSupplyBigInt(targetState = this.state) {
    const raw = targetState?.__rawDraftState || targetState;
    let sum = BigInt(raw.treasuryBalance);
    for (const accKey of Object.keys(raw.accounts || {})) {
      const bal = extractNumericBalance(raw.accounts[accKey]);
      sum += BigInt(bal);
    }
    return sum;
  }

  /**
   * Computes a deterministic SHA-256 Binary Merkle Tree Root Digest over sorted
   * account balances, treasury balance, and resources.
   */
  computeMerkleDigest(targetState = this.state) {
    const raw = targetState?.__rawDraftState || targetState;
    const leaves = [];

    const treasuryLeaf = crypto
      .createHash('sha256')
      .update(`leaf:treasury:${canonicalMerkleSerialize(raw.treasuryBalance)}`, 'utf8')
      .digest('hex');
    leaves.push(treasuryLeaf);

    const accountKeys = Object.keys(raw.accounts || {}).sort();
    for (const accKey of accountKeys) {
      const leafHash = crypto
        .createHash('sha256')
        .update(`leaf:account:${accKey}:${canonicalMerkleSerialize(raw.accounts[accKey])}`, 'utf8')
        .digest('hex');
      leaves.push(leafHash);
    }

    const resourceKeys = Object.keys(raw.resources || {}).sort();
    for (const resKey of resourceKeys) {
      const leafHash = crypto
        .createHash('sha256')
        .update(
          `leaf:resource:${resKey}:${canonicalMerkleSerialize(raw.resources[resKey])}`,
          'utf8'
        )
        .digest('hex');
      leaves.push(leafHash);
    }

    let currentLayer = leaves;
    while (currentLayer.length > 1) {
      const nextLayer = [];
      for (let i = 0; i < currentLayer.length; i += 2) {
        const left = currentLayer[i];
        const right = i + 1 < currentLayer.length ? currentLayer[i + 1] : left;
        const parentHash = crypto
          .createHash('sha256')
          .update(`node:${left}:${right}`, 'utf8')
          .digest('hex');
        nextLayer.push(parentHash);
      }
      currentLayer = nextLayer;
    }

    return currentLayer[0];
  }

  getMerkleDigest() {
    return this.computeMerkleDigest(this.state);
  }

  isRouteAirlocked(routePath) {
    const canonical = canonicalizeInputString(routePath || '/').split('?')[0];
    return this.airlockedRoutes.has(canonical);
  }

  releaseAirlock(routePath = null) {
    if (routePath === null) {
      this.airlockedRoutes.clear();
    } else {
      const canonical = canonicalizeInputString(routePath).split('?')[0];
      this.airlockedRoutes.delete(canonical);
    }
  }

  _verifyStateInvariants(
    draftState,
    preTotalSupplyBigInt,
    isReadOnlyRequest = false,
    preMerkleDigest = null
  ) {
    const raw = draftState?.__rawDraftState || draftState;
    if (
      !raw ||
      typeof raw !== 'object' ||
      !raw.accounts ||
      typeof raw.accounts !== 'object' ||
      Array.isArray(raw.accounts)
    ) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_CORRUPTED_STATE_STRUCTURE',
        detail: 'State accounts map was deleted or corrupted'
      };
    }

    if (
      raw.resources === null ||
      typeof raw.resources !== 'object' ||
      Array.isArray(raw.resources)
    ) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_CORRUPTED_STATE_STRUCTURE',
        detail: 'State resources map was deleted or corrupted'
      };
    }

    if (Object.getOwnPropertySymbols(raw.accounts).length > 0) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_SYMBOL_ACCOUNT_INJECTION',
        detail: 'Unauthorized Symbol key injected into state.accounts'
      };
    }

    const tDesc = Object.getOwnPropertyDescriptor(raw, 'treasuryBalance');
    if (tDesc && (tDesc.get || tDesc.set)) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_CORRUPTED_STATE_STRUCTURE',
        detail: 'Forbidden getter/setter accessor on treasuryBalance'
      };
    }

    const tBal = raw.treasuryBalance;
    if (typeof tBal !== 'number' || Number.isNaN(tBal) || !Number.isFinite(tBal)) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_NAN_OR_INFINITE_BALANCE',
        detail: `Treasury balance became non-finite (${String(tBal)})`
      };
    }
    if (Object.is(tBal, -0) || !Number.isSafeInteger(tBal)) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_NON_INTEGER_BALANCE',
        detail: `Treasury balance became non-integer or unsafe integer (${String(tBal)})`
      };
    }
    if (tBal < 0) {
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_NEGATIVE_BALANCE',
        detail: `Treasury balance became negative (${tBal})`
      };
    }

    let postTotalSupplyBigInt = BigInt(tBal);
    const ownAccountKeys = Object.getOwnPropertyNames(raw.accounts);

    for (const accKey of ownAccountKeys) {
      if (DANGEROUS_PROTO_KEYS.has(accKey)) {
        return {
          valid: false,
          reason: 'INVARIANT_VIOLATION_PROTOTYPE_POLLUTION',
          detail: `Forbidden key "${accKey}" injected into accounts`
        };
      }
      const accDesc = Object.getOwnPropertyDescriptor(raw.accounts, accKey);
      if (accDesc && (accDesc.get || accDesc.set)) {
        return {
          valid: false,
          reason: 'INVARIANT_VIOLATION_CORRUPTED_STATE_STRUCTURE',
          detail: `Forbidden getter/setter accessor injected on account "${accKey}"`
        };
      }
      const entry = raw.accounts[accKey];
      const bal = extractNumericBalance(entry);

      if (typeof bal !== 'number' || Number.isNaN(bal) || !Number.isFinite(bal)) {
        return {
          valid: false,
          reason: 'INVARIANT_VIOLATION_NAN_OR_INFINITE_BALANCE',
          detail: `Account "${accKey}" balance became NaN or Infinite (${String(bal)})`
        };
      }
      if (Object.is(bal, -0) || !Number.isSafeInteger(bal)) {
        return {
          valid: false,
          reason: 'INVARIANT_VIOLATION_NON_INTEGER_BALANCE',
          detail: `Account "${accKey}" balance became non-integer or unsafe integer (${String(bal)})`
        };
      }
      if (bal < 0) {
        return {
          valid: false,
          reason: 'INVARIANT_VIOLATION_NEGATIVE_BALANCE',
          detail: `Account "${accKey}" balance became negative (${bal})`
        };
      }

      if (entry && typeof entry === 'object') {
        const entryErr = inspectStateSubtreeIntegrity(entry, `accounts.${accKey}`);
        if (entryErr) return entryErr;
      }

      postTotalSupplyBigInt += BigInt(bal);
    }

    const resourceErr = inspectStateSubtreeIntegrity(raw.resources, 'resources');
    if (resourceErr) {
      return resourceErr;
    }

    if (postTotalSupplyBigInt !== preTotalSupplyBigInt) {
      const deltaSupply = postTotalSupplyBigInt - preTotalSupplyBigInt;
      return {
        valid: false,
        reason: 'INVARIANT_VIOLATION_TOTAL_SUPPLY_MISMATCH',
        detail: `Conservation law violated: sum(After)=${postTotalSupplyBigInt} != sum(Before)=${preTotalSupplyBigInt} (delta=${deltaSupply > 0n ? '+' : ''}${deltaSupply})`
      };
    }

    if (isReadOnlyRequest && preMerkleDigest) {
      const postDigest = this.computeMerkleDigest(raw);
      if (postDigest !== preMerkleDigest) {
        return {
          valid: false,
          reason: 'INVARIANT_VIOLATION_READ_ONLY_MUTATION',
          detail: 'Read-only request attempted to mutate state'
        };
      }
    }

    return {
      valid: true,
      reason: 'OK',
      postTotalSupplyBigInt
    };
  }

  _synthesizeVirtualPatchRule(request = {}, invariantCheck = {}, routePath = '/') {
    const ephemeralKeys = new Set([
      'idempotencyKey',
      'requestId',
      'traceId',
      'nonce',
      'timestamp',
      'timestampMs',
      'nowMs',
      'ip',
      'clientIp'
    ]);
    const identityKeyRegex =
      /^(?:user|userId|actorUserId|targetUser|targetAccountUserId|accountUserId|buyer|seller|sender|recipient|from|to|account|owner)$/i;
    const knownAccounts = new Set(Object.keys(this.state?.accounts || {}));

    const sources = [
      request.body && typeof request.body === 'object' ? request.body : null,
      request.query && typeof request.query === 'object' ? request.query : null,
      request.params && typeof request.params === 'object' ? request.params : null,
      request
    ].filter(Boolean);

    const exploitTokens = [];
    const identityTokens = [];

    for (const src of sources) {
      for (const key of Object.keys(src)) {
        if (
          ephemeralKeys.has(key) ||
          ['path', 'url', 'method', 'headers', 'body', 'query', 'params'].includes(key)
        ) {
          continue;
        }
        const val = src[key];
        let tokenRegexStr;
        if (typeof val === 'string' && val.length > 0 && val.length <= 64) {
          tokenRegexStr = `"${escapeRegExpLiteral(key)}"\\s*:\\s*"${escapeRegExpLiteral(val)}"`;
        } else if (typeof val === 'number' && Number.isFinite(val)) {
          tokenRegexStr = `"${escapeRegExpLiteral(key)}"\\s*:\\s*${escapeRegExpLiteral(String(val))}`;
        } else if (typeof val === 'boolean') {
          tokenRegexStr = `"${escapeRegExpLiteral(key)}"\\s*:\\s*${String(val)}`;
        } else {
          tokenRegexStr = `"${escapeRegExpLiteral(key)}"`;
        }

        const isKnownAccountRef =
          (typeof val === 'string' && knownAccounts.has(val)) || identityKeyRegex.test(key);
        if (isKnownAccountRef) {
          identityTokens.push(tokenRegexStr);
        } else {
          exploitTokens.push(tokenRegexStr);
        }
      }
      if (exploitTokens.length > 0 || identityTokens.length > 0) break;
    }

    const chosenTokens =
      exploitTokens.length > 0 ? exploitTokens.slice(0, 4) : identityTokens.slice(0, 4);
    let pattern;

    if (chosenTokens.length === 1 && exploitTokens.length > 0) {
      pattern = chosenTokens[0];
    } else if (chosenTokens.length > 0) {
      const lookaheads = chosenTokens.map((tok) => `(?=[\\s\\S]*${tok})`).join('');
      const routeScope =
        exploitTokens.length === 0 ? `(?=[\\s\\S]*${escapeRegExpLiteral(routePath)})` : '';
      pattern = `^${routeScope}${lookaheads}[\\s\\S]*$`;
    } else if (typeof request?.method === 'string' && request.method.trim().length > 0) {
      const methodClean = escapeRegExpLiteral(request.method.trim().toUpperCase());
      pattern = `^(?=[\\s\\S]*"method"\\s*:\\s*"${methodClean}")(?=[\\s\\S]*${escapeRegExpLiteral(routePath)})[\\s\\S]*$`;
    } else {
      pattern = escapeRegExpLiteral(routePath);
    }

    const ruleHash = crypto
      .createHash('sha256')
      .update(`${routePath}:${invariantCheck.reason}:${pattern}`, 'utf8')
      .digest('hex')
      .slice(0, 10)
      .toUpperCase();

    return {
      id: `RULE_AUTONOMOUS_VIRTUAL_PATCH_${ruleHash}`,
      vector: invariantCheck.reason || 'ZERO_DAY_STATE_INVARIANT_VIOLATION',
      type: 'AUTONOMOUS_VIRTUAL_PATCH',
      severity: 'CRITICAL',
      description: `Auto-synthesized virtual patch blocking anomalous request on "${routePath}" (${invariantCheck.detail || invariantCheck.reason})`,
      pattern,
      learnedAt: new Date().toISOString()
    };
  }

  /**
   * Executes `mutationFn(draftState, request)` inside a self-healing transactional envelope.
   */
  executeWithSelfHealing(request = {}, mutationFn, safeguardBot = null) {
    if (typeof mutationFn !== 'function') {
      throw new TypeError(
        'SelfHealingStateCluster.executeWithSelfHealing: mutationFn must be a function'
      );
    }

    const runCore = () => {
      const startHrMs = performance.now();
      const bot =
        safeguardBot instanceof UniversalSafeguardBot ? safeguardBot : this.safeguardBot;
      const rawPath = request?.path || request?.url || '/api/state/mutate';
      const routePath = canonicalizeInputString(rawPath).split('?')[0];
      const methodUpper = String(request?.method || 'POST').toUpperCase();
      const isReadOnlyRequest =
        methodUpper === 'GET' || methodUpper === 'HEAD' || request?.readOnly === true;

      // 1. Pre-execution CoW snapshot, Merkle digest & Conservation-Law baseline
      const preSnapshot = this._cloneState(this.state);
      const preMerkleDigest = this.computeMerkleDigest(preSnapshot);
      const preTotalSupplyBigInt = this._computeTotalSupplyBigInt(preSnapshot);

      // 2. Check Route Circuit Airlock before mutating
      if (this.airlockedRoutes.has(routePath) && !isReadOnlyRequest) {
        return {
          sync: true,
          receipt: {
            ok: false,
            blocked: true,
            status: 503,
            rolledBack: false,
            virtualPatchApplied: false,
            airlockActive: true,
            merkleDigest: preMerkleDigest,
            state: this.getStateSnapshot(),
            reason: 'ROUTE_CIRCUIT_AIRLOCK_ACTIVE',
            detail: `Route "${routePath}" is in protective airlock / read-only degraded mode following an invariant breach`,
            healingTimeMs: Number((performance.now() - startHrMs).toFixed(4))
          }
        };
      }

      // 3. Run SafeguardBot inspection first
      const inspection = bot.inspectRequest(request);
      if (!inspection.allowed) {
        return {
          sync: true,
          receipt: {
            ok: false,
            blocked: true,
            status: inspection.status || 403,
            rolledBack: false,
            virtualPatchApplied: false,
            airlockActive: this.airlockedRoutes.has(routePath),
            merkleDigest: preMerkleDigest,
            state: this.getStateSnapshot(),
            reason: inspection.reason || 'SAFEGUARD_BLOCKED',
            ruleId: inspection.ruleId || null,
            healingTimeMs: Number((performance.now() - startHrMs).toFixed(4))
          }
        };
      }

      // 4. Prepare Copy-on-Write draftState and execute mutationFn
      const rawDraft = this._cloneState(preSnapshot);
      const draftProxy = createDraftStateProxy(rawDraft);

      const finalizeExecution = (mutationError = null) => {
        if (mutationError) {
          this.state = this._cloneState(preSnapshot);
          const restoredDigest = this.computeMerkleDigest(this.state);
          const synthesizedRule = this._synthesizeVirtualPatchRule(
            request,
            {
              reason: 'MUTATION_RUNTIME_EXCEPTION',
              detail: mutationError?.message || String(mutationError)
            },
            routePath
          );
          bot.learnRule(synthesizedRule);
          this.airlockedRoutes.add(routePath);

          const healingTimeMs = Number((performance.now() - startHrMs).toFixed(4));
          const failReceipt = {
            ok: false,
            rolledBack: true,
            virtualPatchApplied: true,
            airlockActive: true,
            merkleDigest: restoredDigest,
            state: this.getStateSnapshot(),
            reason: 'MUTATION_RUNTIME_EXCEPTION',
            detail: mutationError?.message || String(mutationError),
            synthesizedRule,
            virtualPatchRule: synthesizedRule,
            healingTimeMs
          };
          this.incidentHistory.push(failReceipt);
          return failReceipt;
        }

        // 5. Post-execution invariant verification
        const invariantCheck = this._verifyStateInvariants(
          rawDraft,
          preTotalSupplyBigInt,
          isReadOnlyRequest,
          preMerkleDigest
        );

        if (!invariantCheck.valid) {
          this.state = this._cloneState(preSnapshot);
          const restoredDigest = this.computeMerkleDigest(this.state);
          const synthesizedRule = this._synthesizeVirtualPatchRule(
            request,
            invariantCheck,
            routePath
          );
          bot.learnRule(synthesizedRule);
          this.airlockedRoutes.add(routePath);

          const healingTimeMs = Number((performance.now() - startHrMs).toFixed(4));
          const healReceipt = {
            ok: false,
            rolledBack: true,
            virtualPatchApplied: true,
            airlockActive: true,
            merkleDigest: restoredDigest,
            state: this.getStateSnapshot(),
            reason: invariantCheck.reason,
            detail: invariantCheck.detail,
            synthesizedRule,
            virtualPatchRule: synthesizedRule,
            healingTimeMs
          };
          this.incidentHistory.push(healReceipt);
          return healReceipt;
        }

        // 6. Commit valid state transition (unless read-only)
        if (!isReadOnlyRequest) {
          rawDraft.version = (preSnapshot.version ?? 1) + 1;
          this.state = this._cloneState(rawDraft);
        }
        const nextMerkleDigest = this.computeMerkleDigest(this.state);
        const healingTimeMs = Number((performance.now() - startHrMs).toFixed(4));

        return {
          ok: true,
          rolledBack: false,
          virtualPatchApplied: false,
          airlockActive: this.airlockedRoutes.has(routePath),
          merkleDigest: nextMerkleDigest,
          previousMerkleDigest: preMerkleDigest,
          state: this.getStateSnapshot(),
          reason: isReadOnlyRequest ? 'READ_ONLY_OK' : 'COMMITTED',
          totalSupply: Number(invariantCheck.postTotalSupplyBigInt),
          healingTimeMs
        };
      };

      try {
        const maybePromise = mutationFn(draftProxy, request);
        if (maybePromise && typeof maybePromise.then === 'function') {
          return {
            sync: false,
            promise: maybePromise.then(
              () => finalizeExecution(null),
              (err) => finalizeExecution(err || new Error('Async mutation failed'))
            )
          };
        }
        return { sync: true, receipt: finalizeExecution(null) };
      } catch (err) {
        return {
          sync: true,
          receipt: finalizeExecution(err || new Error('Synchronous mutation failed'))
        };
      }
    };

    if (this._activeAsyncCount === 0) {
      const outcome = runCore();
      if (outcome.sync) {
        return createDualSyncAsyncReceipt(outcome.receipt);
      }
      this._activeAsyncCount++;
      const tracked = outcome.promise.finally(() => {
        this._activeAsyncCount--;
      });
      this._mutex = tracked.catch(() => {});
      return tracked;
    }

    this._activeAsyncCount++;
    const chained = this._mutex
      .then(() => {
        const outcome = runCore();
        return outcome.sync ? outcome.receipt : outcome.promise;
      })
      .finally(() => {
        this._activeAsyncCount--;
      });
    this._mutex = chained.catch(() => {});
    return chained;
  }
}

/**
 * MovingTargetKeyRotator — HKDF-SHA256 Ephemeral Epoch Key Rotation
 * K_epoch = HKDF-SHA256(K_master, salt, "agy-mtd-epoch-" + epochIndex)
 * Enforces zero-downtime dual-epoch verification (current epoch `e` and previous epoch `e - 1`)
 * via constant-time `crypto.timingSafeEqual`.
 */
export class MovingTargetKeyRotator {
  /**
   * @param {object|string|Buffer} configOrMasterSecret - `{ masterSecret, salt, epochDurationMs }` or `masterSecret`
   * @param {string|Buffer|object} [saltOrOptions] - Optional salt or `{ salt, epochDurationMs }`
   * @param {number} [epochDurationMsArg=300000] - Epoch window duration in milliseconds
   */
  constructor(configOrMasterSecret = {}, saltOrOptions = undefined, epochDurationMsArg = 300000) {
    let masterSecret;
    let salt = 'agy-mtd-default-hkdf-salt-2026';
    let epochDurationMs = epochDurationMsArg;

    if (
      configOrMasterSecret &&
      typeof configOrMasterSecret === 'object' &&
      !Buffer.isBuffer(configOrMasterSecret)
    ) {
      masterSecret =
        configOrMasterSecret.masterSecret ??
        configOrMasterSecret.masterKey ??
        configOrMasterSecret.secret;
      if (configOrMasterSecret.salt !== undefined) {
        salt = configOrMasterSecret.salt;
      }
      if (configOrMasterSecret.epochDurationMs !== undefined) {
        epochDurationMs = configOrMasterSecret.epochDurationMs;
      }
    } else {
      masterSecret = configOrMasterSecret;
      if (
        saltOrOptions &&
        typeof saltOrOptions === 'object' &&
        !Buffer.isBuffer(saltOrOptions)
      ) {
        if (saltOrOptions.salt !== undefined) salt = saltOrOptions.salt;
        if (saltOrOptions.epochDurationMs !== undefined) {
          epochDurationMs = saltOrOptions.epochDurationMs;
        }
      } else if (typeof saltOrOptions === 'string' || Buffer.isBuffer(saltOrOptions)) {
        salt = saltOrOptions;
      } else if (typeof saltOrOptions === 'number') {
        epochDurationMs = saltOrOptions;
      }
    }

    if (
      (typeof masterSecret !== 'string' && !Buffer.isBuffer(masterSecret)) ||
      masterSecret.length === 0
    ) {
      throw new TypeError(
        'MovingTargetKeyRotator: masterSecret must be a non-empty string or Buffer'
      );
    }
    if ((typeof salt !== 'string' && !Buffer.isBuffer(salt)) || salt.length === 0) {
      throw new TypeError('MovingTargetKeyRotator: salt must be a non-empty string or Buffer');
    }
    if (!Number.isFinite(epochDurationMs) || epochDurationMs < 1) {
      throw new RangeError(
        'MovingTargetKeyRotator: epochDurationMs must be a finite number >= 1'
      );
    }

    this.masterSecretBuf = Buffer.isBuffer(masterSecret)
      ? Buffer.from(masterSecret)
      : Buffer.from(masterSecret, 'utf8');
    this.saltBuf = Buffer.isBuffer(salt) ? Buffer.from(salt) : Buffer.from(salt, 'utf8');
    this.epochDurationMs = epochDurationMs;
  }

  getEpochIndex(nowMs = Date.now()) {
    if (!Number.isFinite(nowMs) || nowMs < 0 || Object.is(nowMs, -0)) {
      throw new RangeError(
        'MovingTargetKeyRotator.getEpochIndex: nowMs must be a finite non-negative number'
      );
    }
    const idx = Math.floor(nowMs / this.epochDurationMs);
    return idx === 0 ? 0 : idx;
  }

  deriveEpochKey(epochIndex) {
    if (!Number.isSafeInteger(epochIndex) || epochIndex < 0 || Object.is(epochIndex, -0)) {
      throw new RangeError(
        'MovingTargetKeyRotator.deriveEpochKey: epochIndex must be a non-negative safe integer'
      );
    }
    const infoBuf = Buffer.from(`agy-mtd-epoch-${epochIndex}`, 'utf8');
    const derivedArrayBuffer = crypto.hkdfSync(
      'sha256',
      this.masterSecretBuf,
      this.saltBuf,
      infoBuf,
      32
    );
    return Buffer.from(derivedArrayBuffer);
  }

  deriveEpochKeyHex(epochIndex) {
    return this.deriveEpochKey(epochIndex).toString('hex');
  }

  signToken(payloadObj, nowMs = Date.now()) {
    if (!payloadObj || typeof payloadObj !== 'object' || Array.isArray(payloadObj)) {
      throw new TypeError(
        'MovingTargetKeyRotator.signToken: payloadObj must be a non-null plain object'
      );
    }
    const epochIndex = this.getEpochIndex(nowMs);
    const epochKey = this.deriveEpochKey(epochIndex);

    const header = {
      alg: 'HKDF-HS256',
      typ: 'AGY-MTD',
      ep: epochIndex,
      iat: Math.floor(nowMs)
    };

    const headerB64 = Buffer.from(JSON.stringify(header), 'utf8').toString('base64url');
    const payloadB64 = Buffer.from(JSON.stringify(payloadObj), 'utf8').toString('base64url');
    const signingInput = `${headerB64}.${payloadB64}`;

    const signatureB64 = crypto
      .createHmac('sha256', epochKey)
      .update(signingInput, 'utf8')
      .digest('base64url');

    return `${signingInput}.${signatureB64}`;
  }

  verifyToken(tokenStr, nowMs = Date.now()) {
    if (typeof tokenStr !== 'string' || tokenStr.trim().length === 0) {
      return {
        valid: false,
        reason: 'MALFORMED_TOKEN',
        payload: null,
        epochIndex: null,
        currentEpoch: null,
        rotatedEpoch: false
      };
    }
    if (!Number.isFinite(nowMs) || nowMs < 0 || Object.is(nowMs, -0)) {
      return {
        valid: false,
        reason: 'INVALID_TIMESTAMP',
        payload: null,
        epochIndex: null,
        currentEpoch: null,
        rotatedEpoch: false
      };
    }

    const parts = tokenStr.split('.');
    if (parts.length !== 3 || !parts[0] || !parts[1] || !parts[2]) {
      return {
        valid: false,
        reason: 'MALFORMED_TOKEN_STRUCTURE',
        payload: null,
        epochIndex: null,
        currentEpoch: null,
        rotatedEpoch: false
      };
    }

    const [headerB64, payloadB64, sigB64] = parts;
    if (!/^[A-Za-z0-9_-]+$/.test(headerB64) || !/^[A-Za-z0-9_-]+$/.test(payloadB64)) {
      return {
        valid: false,
        reason: 'MALFORMED_TOKEN_ENCODING',
        payload: null,
        epochIndex: null,
        currentEpoch: null,
        rotatedEpoch: false
      };
    }

    let header;
    let payload;
    let candidateSigBuf;
    try {
      const headerBuf = Buffer.from(headerB64, 'base64url');
      const payloadBuf = Buffer.from(payloadB64, 'base64url');
      if (
        headerBuf.toString('base64url') !== headerB64 ||
        payloadBuf.toString('base64url') !== payloadB64
      ) {
        return {
          valid: false,
          reason: 'MALFORMED_TOKEN_ENCODING',
          payload: null,
          epochIndex: null,
          currentEpoch: null,
          rotatedEpoch: false
        };
      }
      header = JSON.parse(headerBuf.toString('utf8'));
      payload = JSON.parse(payloadBuf.toString('utf8'));
      candidateSigBuf = Buffer.from(sigB64, 'base64url');
    } catch {
      return {
        valid: false,
        reason: 'MALFORMED_TOKEN_ENCODING',
        payload: null,
        epochIndex: null,
        currentEpoch: null,
        rotatedEpoch: false
      };
    }

    if (
      !header ||
      typeof header !== 'object' ||
      Array.isArray(header) ||
      header.alg !== 'HKDF-HS256' ||
      !Number.isSafeInteger(header.ep) ||
      header.ep < 0 ||
      Object.is(header.ep, -0) ||
      !payload ||
      typeof payload !== 'object' ||
      Array.isArray(payload)
    ) {
      return {
        valid: false,
        reason: 'INVALID_TOKEN_HEADER',
        payload: null,
        epochIndex: null,
        currentEpoch: null,
        rotatedEpoch: false
      };
    }

    const currentEpoch = this.getEpochIndex(nowMs);
    const signingInput = `${headerB64}.${payloadB64}`;

    const currKey = this.deriveEpochKey(currentEpoch);
    const expectedCurrBuf = crypto.createHmac('sha256', currKey).update(signingInput, 'utf8').digest();

    const prevEpoch = currentEpoch > 0 ? currentEpoch - 1 : 0;
    const prevKey = this.deriveEpochKey(prevEpoch);
    const expectedPrevBuf = crypto.createHmac('sha256', prevKey).update(signingInput, 'utf8').digest();

    const isCanonicalSig =
      candidateSigBuf.length === 32 &&
      /^[A-Za-z0-9_-]{43}$/.test(sigB64) &&
      candidateSigBuf.toString('base64url') === sigB64;
    const paddedCandidateBuf = isCanonicalSig ? candidateSigBuf : Buffer.alloc(32);

    const matchesCurrSig =
      crypto.timingSafeEqual(expectedCurrBuf, paddedCandidateBuf) && isCanonicalSig;
    const matchesPrevSig =
      crypto.timingSafeEqual(expectedPrevBuf, paddedCandidateBuf) && isCanonicalSig;

    if (matchesCurrSig && header.ep === currentEpoch) {
      return {
        valid: true,
        reason: 'VERIFIED_CURRENT_EPOCH',
        payload,
        epochIndex: currentEpoch,
        currentEpoch,
        rotatedEpoch: false
      };
    }

    if (currentEpoch > 0 && matchesPrevSig && header.ep === currentEpoch - 1) {
      return {
        valid: true,
        reason: 'VERIFIED_PREVIOUS_EPOCH_GRACE_WINDOW',
        payload,
        epochIndex: currentEpoch - 1,
        currentEpoch,
        rotatedEpoch: true
      };
    }

    if (header.ep < currentEpoch - 1 || header.ep > currentEpoch) {
      const claimedKey = this.deriveEpochKey(header.ep);
      const expectedClaimedBuf = crypto
        .createHmac('sha256', claimedKey)
        .update(signingInput, 'utf8')
        .digest();
      const matchesClaimedSig =
        crypto.timingSafeEqual(expectedClaimedBuf, paddedCandidateBuf) && isCanonicalSig;

      if (matchesClaimedSig) {
        return {
          valid: false,
          reason: header.ep < currentEpoch - 1 ? 'EPOCH_KEY_ROTATED_OUT' : 'FUTURE_EPOCH_REJECTED',
          payload: null,
          epochIndex: header.ep,
          currentEpoch,
          rotatedEpoch: false
        };
      }
    }

    return {
      valid: false,
      reason: isCanonicalSig ? 'SIGNATURE_MISMATCH' : 'MALFORMED_SIGNATURE_LENGTH',
      payload: null,
      epochIndex: header.ep,
      currentEpoch,
      rotatedEpoch: false
    };
  }
}
