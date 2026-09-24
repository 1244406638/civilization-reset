const fs=require('fs'),assert=require('assert/strict'),r=require('../docs/lobby_rules.js');
const fx=JSON.parse(fs.readFileSync(__dirname+'/../docs/接口与页面样例.json')),results=[];
function test(name,f){f();results.push({name,status:'PASS'});}
test('正常进度68%',()=>assert.equal(r.progressRatio(fx.global_campaign),.68));
test('目标为0不伪造百分比',()=>assert.equal(r.progressRatio({current:1,target:0}),null));
test('超目标填充截到100%',()=>assert.equal(r.progressRatio({current:120,target:100}),1));
test('达标筹备不显示已开放',()=>assert.equal(r.canShowPublished(fx.preparing),false));
test('服务已发布才显示开放',()=>assert.equal(r.canShowPublished(fx.published),true));
test('在线可匹配',()=>assert.equal(r.canPrepare(fx.lobby,true,false),true));
test('离线关闭弹窗仍禁匹配',()=>assert.equal(r.canPrepare(fx.lobby,false,false),false));
test('原对局有效不能新匹配',()=>assert.equal(r.canPrepare({...fx.lobby,active_session:{kind:'match',match_id:'x'}},true,false),false));
test('原队列有效不能新匹配',()=>assert.equal(r.canPrepare({...fx.lobby,active_session:{kind:'queue',ticket_id:'x'}},true,false),false));
test('在途禁止重入',()=>assert.equal(r.canPrepare(fx.lobby,true,true),false));
test('切角色丢弃旧回包',()=>assert.equal(r.acceptReply(fx.scope,{...fx.scope,role_id:'old'}),false));
test('取消后旧请求丢弃',()=>assert.equal(r.acceptReply(fx.scope,{...fx.scope,request_id:'old'}),false));
test('旧进度revision不回退',()=>assert.equal(r.acceptCampaign(fx.published,fx.global_campaign),false));
test('新campaign需显式切换不能混加',()=>assert.equal(r.acceptCampaign(fx.global_campaign,{...fx.published,campaign_id:'next'}),false));
test('同导航只消费一次',()=>{const s=new Set();assert.equal(r.acceptNavigation(s,'n'),true);assert.equal(r.acceptNavigation(s,'n'),false);});
fs.writeFileSync(__dirname+'/规则本地校验.json',JSON.stringify({scope:'pure_reference_functions_only',passed:results.length,results},null,2));console.log('PASS '+results.length);
