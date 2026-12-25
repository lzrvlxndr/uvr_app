package ru.uvr.stand;
import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import android.webkit.*;
import android.widget.Toast;
import java.io.*;
import java.util.Collections;
public final class MainActivity extends Activity {
    static final String ROOT="https://uvr.example/";
    static final String XLSX="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private ValueCallback<Uri[]> pending;
    private byte[] export;
    private WebView web;
    static String mime(String path){
        if(path.endsWith(".wasm"))return "application/wasm";
        if(path.endsWith(".js")||path.endsWith(".mjs"))return "text/javascript";
        if(path.endsWith(".html"))return "text/html";
        if(path.endsWith(".json"))return "application/json";
        if(path.endsWith(".css"))return "text/css";
        return "application/octet-stream";
    }
    @Override public void onCreate(Bundle state){
        super.onCreate(state);
        web=new WebView(this);
        setContentView(web);
        WebSettings settings=web.getSettings();
        settings.setJavaScriptEnabled(true);
        settings.setDomStorageEnabled(true);
        settings.setAllowFileAccess(false);
        web.setWebViewClient(new WebViewClient(){
            @Override public boolean shouldOverrideUrlLoading(WebView w,WebResourceRequest r){return true;}
            @Override public WebResourceResponse shouldInterceptRequest(WebView w,WebResourceRequest r){
                String path=r.getUrl().getPath();
                if(r.getUrl().toString().startsWith(ROOT)&&path!=null&&!path.contains("..")){
                    if(path.equals("/"))path="/index.html";
                    try{return new WebResourceResponse(mime(path),null,getAssets().open(path.substring(1)));}
                    catch(IOException ignored){}
                }
                return new WebResourceResponse("text/plain","UTF-8",404,"Missing",Collections.emptyMap(),new ByteArrayInputStream(new byte[0]));
            }
        });
        web.setWebChromeClient(new WebChromeClient(){
            @Override public boolean onShowFileChooser(WebView w,ValueCallback<Uri[]> callback,FileChooserParams params){
                if(pending!=null)pending.onReceiveValue(null);
                pending=callback;
                startActivityForResult(new Intent(Intent.ACTION_OPEN_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE).setType("*/*"),1);
                return true;
            }
        });
        web.addJavascriptInterface(new Files(),"AndroidFiles");
        web.loadUrl(ROOT+"index.html");
    }
    public final class Files {
        @JavascriptInterface public void write(String name,String base64){
            byte[] data=android.util.Base64.decode(base64,0);
            runOnUiThread(new Runnable(){ public void run(){
                export=data;
                startActivityForResult(new Intent(Intent.ACTION_CREATE_DOCUMENT).addCategory(Intent.CATEGORY_OPENABLE)
                    .setType(XLSX).putExtra(Intent.EXTRA_TITLE,name),2);
            }});
        }
    }
    @Override protected void onActivityResult(int request,int result,Intent data){
        super.onActivityResult(request,result,data);
        Uri uri=result==RESULT_OK&&data!=null?data.getData():null;
        if(request==1&&pending!=null){
            pending.onReceiveValue(uri==null?null:new Uri[]{uri});
            pending=null;
        }
        if(request==2){
            if(uri!=null&&export!=null){
                try(OutputStream stream=getContentResolver().openOutputStream(uri)){stream.write(export);}
                catch(Exception e){Toast.makeText(this,"Ошибка сохранения",Toast.LENGTH_LONG).show();}
            }
            export=null;
        }
    }
}
