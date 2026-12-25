# Учебный стенд 
# Разработка мобильного приложения для учёта мероприятий и анализа охвата студентов в рамках воспитательной и внеучебной работы университета

| Вход | Пароль | Полномочия |
|---|---|---|
| admin | Demo-100 | Владелец |
| anna | Demo-201 | Сотрудник |
| oleg | Demo-202 | Сотрудник |
| student | Demo-300 | Студент |


## Разработка

Из корня исходников с .NET SDK 8.0.408 выполните по порядку.

```powershell
dotnet run --project Tests -c Release
dotnet publish Client -c Release -o out/web
dotnet publish Windows -c Release -r win-x64 --self-contained true -o out/windows
```

Запуск веб-клиента отдельно для разработки с Python 3.

```powershell
python -m http.server 8080 --bind 127.0.0.1 --directory out/web/wwwroot
```

Откройте http://127.0.0.1:8080 в современном браузере. Для Android установите JDK 17 или 21, Android SDK Platform 35, Build Tools 35.0.0, Python 3.10+. В PATH должны находиться java, javac, keytool и python. Пример для PowerShell.

```powershell
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
$env:UVR_PASS = [System.Net.NetworkCredential]::new('', (Read-Host 'Пароль ключа' -AsSecureString)).Password
python Android/package.py
Remove-Item Env:UVR_PASS
```

Пароль от шести символов. При первом запуске создаётся собственный ключ ~/.android/uvr-demo.p12. Не добавляйте его в репозиторий. У APK из комплекта другой ключ. Перед установкой пересобранного APK с тем же идентификатором потребуется удалить прежний, что удалит его локальные данные. Итоговый файл находится в out/android/UVR.apk. Для всех этапов вместе после установки переменных можно выполнить .\build.ps1 или bash build.sh.

Открывайте UVR.sln для навигации по C#. Android собирается отдельно. Точка входа Windows требует опубликованной папки клиента. Полное объяснение и сценарий выступления — в отдельном конспекте.

## Интерфейсный тест

Необязательно, после публикации клиента. Запускается из корня проекта в отдельном браузерном профиле, порт 8112 должен быть свободен.

```powershell
python -m pip install playwright openpyxl
python -m playwright install chromium
python Tests/ui.py
```

Контрольные сообщения — UI OK и Roles OK. Примеры в Examples включают шаблон и отчёт по тестовым данным (2 события, 4 посещения, 3 человека).
