"""Run from the repository root, after publishing Client."""
from pathlib import Path
import os, subprocess as sp, shutil, zipfile
root=Path.cwd()
sdk=Path(os.environ['ANDROID_HOME'])
bt=sdk/'build-tools'/'35.0.0'
jar=sdk/'platforms'/'android-35'/'android.jar'
tools=lambda n: str(bt/(n+('.bat' if n in ('d8','apksigner') else '.exe') if os.name=='nt' else n))
out=root/'out'/'android'
out.mkdir(parents=True,exist_ok=True)
def run(*args):
    sp.run([str(x) for x in args],check=True)
www=root/'out/web/wwwroot'
assert (www/'_framework/blazor.boot.json').exists()
classes=out/'classes'
if classes.exists():shutil.rmtree(classes)
classes.mkdir()
run('javac','-encoding','UTF-8','-source','8','-target','8','-bootclasspath',jar,'-d',classes,'Android/MainActivity.java')
run(tools('d8'),'--min-api','26','--lib',jar,'--output',out,*classes.rglob('*.class'))
raw=out/'raw.apk'
run(tools('aapt'),'package','-f','-M','Android/AndroidManifest.xml','-I',jar,'-F',raw)
with zipfile.ZipFile(raw,'a',zipfile.ZIP_DEFLATED) as z:
    z.write(out/'classes.dex','classes.dex')
    for f in www.rglob('*'):
        if f.is_file() and f.suffix not in ['.br','.gz']:
            z.write(f,'assets/'+f.relative_to(www).as_posix())
run(tools('zipalign'),'-f','4',raw,out/'aligned.apk')
key=Path(os.environ.get('UVR_KEY',str(Path.home()/'.android'/'uvr-demo.p12')))
key.parent.mkdir(parents=True,exist_ok=True)
if not key.exists():
    run('keytool','-genkeypair','-keystore',key,'-storetype','PKCS12','-alias','uvr','-keyalg','RSA','-keysize','2048','-validity','3650','-dname','CN=UVR Demo','-storepass:env','UVR_PASS')
apk=out/'UVR.apk'
run(tools('apksigner'),'sign','--ks',key,'--ks-pass','env:UVR_PASS','--out',apk,out/'aligned.apk')
run(tools('apksigner'),'verify','--verbose',apk)
