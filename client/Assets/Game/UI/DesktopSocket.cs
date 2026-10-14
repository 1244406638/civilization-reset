#if UNITY_STANDALONE_WIN || UNITY_ANDROID || UNITY_EDITOR
using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
namespace CivilizationReset {
    // Use a directly configured SslStream: this engine's ClientWebSocket drops its certificate callback.
    public static class DesktopSocket {
        public static async Task<WebSocket> Connect(Uri uri,CancellationToken cancel){
            if(uri.Scheme!="wss"||uri.Host!="193.112.177.60"||uri.Port!=443||uri.PathAndQuery!="/room")throw new InvalidOperationException("Unexpected desktop room endpoint");
            var tcp=new TcpClient();SslStream tls=null;
            try{
                using(cancel.Register(()=>tcp.Dispose())){
                    await tcp.ConnectAsync(uri.Host,uri.Port);
                    tls=new SslStream(new NetworkStream(tcp.Client,true),false,(sender,cert,chain,errors)=>DesktopTransport.ValidateSocket(cert));
                    await tls.AuthenticateAsClientAsync(uri.Host,null,SslProtocols.Tls12,false);
                    var nonce=new byte[16];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(nonce);
                    var key=Convert.ToBase64String(nonce);
                    var request=Encoding.ASCII.GetBytes("GET /room HTTP/1.1\r\nHost: "+uri.Host+"\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Key: "+key+"\r\n\r\n");
                    await tls.WriteAsync(request,0,request.Length,cancel);
                    var header=new StringBuilder();var one=new byte[1];
                    while(header.Length<8192&&!header.ToString().EndsWith("\r\n\r\n",StringComparison.Ordinal)){
                        if(await tls.ReadAsync(one,0,1,cancel)!=1)throw new IOException("Room upgrade closed");header.Append((char)one[0]);
                    }
                    var lines=header.ToString().Split(new[]{"\r\n"},StringSplitOptions.None);
                    if(!lines[0].StartsWith("HTTP/1.1 101 ",StringComparison.Ordinal)||!header.ToString().EndsWith("\r\n\r\n"))throw new IOException("Room upgrade rejected");
                    string accept=null,upgrade=null,connection=null;
                    foreach(var line in lines){int split=line.IndexOf(':');if(split<0)continue;var name=line.Substring(0,split);var value=line.Substring(split+1).Trim();if(name.Equals("Sec-WebSocket-Accept",StringComparison.OrdinalIgnoreCase))accept=value;if(name.Equals("Upgrade",StringComparison.OrdinalIgnoreCase))upgrade=value;if(name.Equals("Connection",StringComparison.OrdinalIgnoreCase))connection=value;}
                    string expected;using(var sha=SHA1.Create())expected=Convert.ToBase64String(sha.ComputeHash(Encoding.ASCII.GetBytes(key+"258EAFA5-E914-47DA-95CA-C5AB0DC85B11")));
                    if(accept!=expected||!string.Equals(upgrade,"websocket",StringComparison.OrdinalIgnoreCase)||connection==null||Array.Find(connection.Split(','),v=>v.Trim().Equals("Upgrade",StringComparison.OrdinalIgnoreCase))==null)throw new IOException("Invalid room upgrade response");
                    cancel.ThrowIfCancellationRequested();return WebSocket.CreateFromStream(tls,false,null,TimeSpan.FromSeconds(2));
                }
            }catch{tls?.Dispose();tcp.Dispose();throw;}
        }
    }
}
#endif
