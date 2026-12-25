using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        var form = new Form {Text="УВР · Внеучебная работа", Width=1340,Height=870,MinimumSize=new Size(410,600),StartPosition=FormStartPosition.CenterScreen};
        var view = new WebView2 {Dock=DockStyle.Fill};
        form.Controls.Add(view);
        form.Shown+=async (_,_)=>{
            try
            {
                var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"UvrStand","Profile");
                var env=await CoreWebView2Environment.CreateAsync(null,path);
                await view.EnsureCoreWebView2Async(env);
                var core=view.CoreWebView2;
                core.SetVirtualHostNameToFolderMapping("uvr.example",Path.Combine(AppContext.BaseDirectory,"wwwroot"),CoreWebView2HostResourceAccessKind.Deny);
                core.NavigationStarting+=(_,e)=>e.Cancel=!e.Uri.StartsWith("https://uvr.example/");
                core.DownloadStarting+=(_,e)=>{
                    using var dialog=new SaveFileDialog {FileName=Path.GetFileName(e.ResultFilePath),Filter="Excel (*.xlsx)|*.xlsx",DefaultExt="xlsx"};
                    if(dialog.ShowDialog(form)==DialogResult.OK){e.ResultFilePath=dialog.FileName;e.Handled=true;}
                    else e.Cancel=true;
                };
                core.Navigate("https://uvr.example/index.html");
            }
            catch(Exception ex){MessageBox.Show("Проверьте установку Microsoft Edge WebView2 Runtime.\n"+ex.Message);form.Close();}
        };
        Application.Run(form);
    }
}
