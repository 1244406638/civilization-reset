// Run with Node: node qa/nickname_cases.cjs. Pure format checks; no game server involved.
'use strict';
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const { inspectNickname, nicknameKey } = require('../docs/nickname_rules.js');
const cases = [
  {name:'empty', raw:'', code:'NAME_EMPTY', normalized:'', length:0},
  {name:'only spaces', raw:'   ', code:'NAME_EMPTY', normalized:'', length:0},
  {name:'one codepoint', raw:'晴', code:'NAME_LENGTH', normalized:'晴', length:1},
  {name:'two Chinese codepoints', raw:'晴川', code:null, normalized:'晴川', length:2},
  {name:'twelve codepoints', raw:'一二三四五六七八九十天地', code:null, normalized:'一二三四五六七八九十天地', length:12},
  {name:'thirteen codepoints', raw:'一二三四五六七八九十天地人', code:'NAME_LENGTH', normalized:'一二三四五六七八九十天地人', length:13},
  {name:'fullwidth NFKC', raw:' ＡＢ１２ ', code:null, normalized:'AB12', length:4},
  {name:'internal whitespace', raw:'晴 川', code:'NAME_CHARACTERS', normalized:'晴 川', length:3},
  {name:'emoji', raw:'晴😀', code:'NAME_CHARACTERS', normalized:'晴😀', length:2},
  {name:'punctuation', raw:'晴川！', code:'NAME_CHARACTERS', normalized:'晴川!', length:3},
  {name:'supplementary Han codepoints', raw:'𠀀𠀁', code:null, normalized:'𠀀𠀁', length:2},
  {name:'IME composition is untouched', raw:' ＡＢ１２！ ', composing:true, state:'composing', code:null, normalized:null, length:null},
];
const results=cases.map(c=>{
  const result=inspectNickname(c.raw,c.composing===true);
  for(const key of ['code','normalized','length'])assert.equal(result[key],c[key],c.name+': '+key);
  if(c.composing){assert.equal(result.state,'composing');assert.equal(result.display,c.raw);}
  else assert.equal(result.display,c.normalized);
  return {name:c.name,status:'passed'};
});
assert.equal(nicknameKey(inspectNickname('Ａb１２').normalized),nicknameKey(inspectNickname('ab12').normalized));
results.push({name:'fullwidth and ASCII case share one uniqueness key',status:'passed'});
fs.writeFileSync(path.join(__dirname,'昵称本地校验.json'),JSON.stringify({runtime:'Node.js',cases:results,passed:results.length,server_name_availability_tested:false,platform_IME_tested:false},null,2)+'\n');
console.log(JSON.stringify({local_format_cases_passed:results.length,server_connected:false}));
