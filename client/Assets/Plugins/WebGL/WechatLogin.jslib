mergeInto(LibraryManager.library, {
  CR_WechatLogin: function(targetPtr, requestPtr) {
    var target = UTF8ToString(targetPtr), request = UTF8ToString(requestPtr);
    var platform = typeof wx !== 'undefined' ? wx : (typeof GameGlobal !== 'undefined' ? GameGlobal.wx : null);
    var sent = false;
    var report = function(code, error) {
      if (sent) return;
      sent = true;
      SendMessage(target, 'OnWechatCode', JSON.stringify({request_id: request, code: code || '', error: error || ''}));
    };
    if (!platform || typeof platform.login !== 'function') { report('', 'UNSUPPORTED_PLATFORM'); return; }
    try {
      platform.login({timeout: 8000,
        success: function(result) { if (result && typeof result.code === 'string' && result.code.length > 0 && result.code.length <= 512) report(result.code, ''); else report('', 'PLATFORM_CODE_INVALID'); },
        fail: function() { report('', 'PLATFORM_LOGIN_FAILED'); }
      });
    } catch (error) { report('', 'PLATFORM_LOGIN_FAILED'); }
  }
});
