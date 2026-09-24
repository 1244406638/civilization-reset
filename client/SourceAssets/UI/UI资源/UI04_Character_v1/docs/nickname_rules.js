/** UI04 nickname format reference. Pure local checks; availability/content approval stays server-side. */
'use strict';
const NAME_RE = /^[\p{Script=Han}A-Za-z0-9]{2,12}$/u;
function inspectNickname(raw, isComposing = false) {
  if (isComposing) return { state: 'composing', display: String(raw), normalized: null, length: null, code: null };
  const name = String(raw).normalize('NFKC').trim();
  const length = Array.from(name).length;
  const code = length === 0 ? 'NAME_EMPTY' : length < 2 || length > 12 ? 'NAME_LENGTH'
    : NAME_RE.test(name) ? null : 'NAME_CHARACTERS';
  return { state: code ? 'invalid' : 'format_valid', display: name, normalized: name, length, code };
}
function nicknameKey(normalized) {
  return normalized.replace(/[A-Z]/g, ch => ch.toLowerCase());
}
const rules = { min_codepoints: 2, max_codepoints: 12, normalization: 'NFKC',
  allow: 'Unicode Script=Han, ASCII A-Z/a-z/0-9', uniqueness_scope: 'server_id',
  key: 'NFKC + trim + ASCII lowercase; use an explicit binary key column',
  auto_submit_on_keyboard_done: false };
if (typeof module !== 'undefined') module.exports = { inspectNickname, nicknameKey, rules };
