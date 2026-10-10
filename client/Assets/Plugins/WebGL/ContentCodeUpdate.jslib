mergeInto(LibraryManager.library, {
  CR_UpdateCheck: function(targetPtr) {
    var target = UTF8ToString(targetPtr);
    var platform = typeof wx !== 'undefined' ? wx : (typeof GameGlobal !== 'undefined' ? GameGlobal.wx : null);
    var report = function(status) { SendMessage(target, 'OnPlatformStatus', status); };
    if (!platform || !platform.getUpdateManager) { report('unsupported'); return; }
    if (Module.crCodeUpdate) { report(Module.crCodeUpdate.status); return; }
    var state = Module.crCodeUpdate = { status: 'downloading', manager: platform.getUpdateManager() };
    var change = function(status) { state.status = status; report(status); };
    state.manager.onCheckForUpdate(function(result) { if(state.status !== 'ready') change(result.hasUpdate ? 'downloading' : 'current'); });
    state.manager.onUpdateReady(function() { change('ready'); });
    state.manager.onUpdateFailed(function() { change('failed'); });
    report(state.status);
  },
  CR_UpdateApply: function() {
    var state = Module.crCodeUpdate;
    if (state && state.status === 'ready') { state.status = 'applying'; state.manager.applyUpdate(); }
  }
});
