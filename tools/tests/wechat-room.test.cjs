// Execute the shipped bridge with a fake SocketTask; never contacts WeChat.
const assert=require('node:assert/strict'),fs=require('node:fs'),vm=require('node:vm');
const events=[],tasks=[];
const ctx={LibraryManager:{library:{}},UTF8ToString:x=>x,SendMessage:(...x)=>events.push(x),mergeInto:Object.assign,
 wx:{connectSocket:()=>{const t={sent:[],closed:0,send(o){this.sent.push(o.data);o.success?.();},close(){this.closed++;},onOpen(f){this.open=f;},onMessage(f){this.message=f;},onError(f){this.error=f;},onClose(f){this.end=f;}};tasks.push(t);return t;}}};
vm.createContext(ctx);vm.runInContext(fs.readFileSync('client/Assets/Plugins/WebGL/WechatRoom.jslib','utf8'),ctx);
const api=ctx.LibraryManager.library;ctx.CRRoomSocket=api.$CRRoomSocket;
api.CR_RoomOpen('page',1,'wss://example.invalid/room','private-ticket');tasks[0].open();
assert.deepEqual(JSON.parse(tasks[0].sent[0]),{type:'authenticate',room_ticket:'private-ticket'});
tasks[0].message({data:'snapshot'});assert.equal(JSON.parse(events.at(-1)[2]).text,'snapshot');
api.CR_RoomSend(1,'move');assert.equal(events.at(-1)[1],'OnWechatRoomSent');
api.CR_RoomOpen('page2',2,'wss://example.invalid/room','second-ticket');assert.equal(tasks[0].closed,1);
const count=events.length;tasks[0].message({data:'stale'});tasks[0].error();assert.equal(events.length,count);
api.CR_RoomSend(1,'stale');assert.equal(tasks[1].sent.length,0);
tasks[1].open();tasks[1].message({data:new Uint8Array([1])});assert.equal(JSON.parse(events.at(-1)[2]).text,'disconnected');
const errors=events.length;tasks[1].end();tasks[1].error();assert.equal(events.length,errors);
api.CR_RoomOpen('page3',3,'http://example.invalid/room','ticket');assert.equal(tasks.length,2);
api.CR_RoomOpen('page4',4,'wss://example.invalid/room','ticket');tasks[2].open();
api.CR_RoomSend(4,'x'.repeat(2049));assert.equal(JSON.parse(events.at(-1)[2]).text,'disconnected');
api.CR_RoomOpen('page5',5,'wss://example.invalid/room','ticket');tasks[3].open();api.CR_RoomClose();
const closed=events.length;tasks[3].end();assert.equal(events.length,closed);
assert(!JSON.stringify(events).includes('private-ticket'));console.log('WeChat room bridge PASS: auth, messages, ack, stale callbacks, invalid URL, binary, oversize, close, credential isolation');
