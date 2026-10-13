mergeInto(LibraryManager.library, {
  $CRRoomSocket: { current: null },
  CR_RoomOpen__deps: ['$CRRoomSocket'],
  CR_RoomOpen: function(targetPtr, generation, urlPtr, grantPtr) {
    var target=UTF8ToString(targetPtr), url=UTF8ToString(urlPtr), grant=UTF8ToString(grantPtr);
    var old=CRRoomSocket.current; CRRoomSocket.current=null;
    if(old)try{old.task.close({});}catch(e){}
    var state={target:target,generation:generation,task:null,failed:false}; CRRoomSocket.current=state;
    var report=function(text){if(CRRoomSocket.current===state)SendMessage(target,'OnWechatRoomEvent',JSON.stringify({generation:generation,text:text}));};
    var fail=function(){grant="";if(state.failed)return;state.failed=true;report('disconnected');if(state.task)try{state.task.close({});}catch(e){}};
    var wxapi=typeof wx!=='undefined'?wx:typeof GameGlobal!=='undefined'?GameGlobal.wx:null;
    if(!wxapi||typeof wxapi.connectSocket!=='function'||!/^wss:\/\/[^/?#]+\/room$/.test(url)){fail();return;}
    try {
      var task=wxapi.connectSocket({url:url,fail:fail});state.task=task;
      task.onOpen(function(){if(CRRoomSocket.current!==state||state.failed)return;try{task.send({data:JSON.stringify({type:'authenticate',room_ticket:grant}),fail:fail});grant='';}catch(e){fail();}});
      task.onMessage(function(message){if(state.failed)return;if(!message||typeof message.data!=='string'||message.data.length>65536){fail();return;}report(message.data);});
      task.onError(fail);task.onClose(fail);
    }catch(e){grant='';fail();}
  },
  CR_RoomSend__deps: ['$CRRoomSocket'],
  CR_RoomSend: function(generation, textPtr) {
    var state=CRRoomSocket.current,text=UTF8ToString(textPtr);
    if(!state||state.generation!==generation||state.failed)return;
    var fail=function(){if(CRRoomSocket.current===state&&!state.failed){state.failed=true;SendMessage(state.target,'OnWechatRoomEvent',JSON.stringify({generation:generation,text:'disconnected'}));try{state.task.close({});}catch(e){}}};
    if(text.length>2048){fail();return;}
    try{state.task.send({data:text,success:function(){if(CRRoomSocket.current===state)SendMessage(state.target,'OnWechatRoomSent',String(generation));},fail:fail});}catch(e){fail();}
  },
  CR_RoomClose__deps: ['$CRRoomSocket'],
  CR_RoomClose: function(){var state=CRRoomSocket.current;CRRoomSocket.current=null;if(state)try{state.task.close({});}catch(e){}}
});
