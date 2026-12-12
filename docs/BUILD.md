# Сборка из корня чистого клона
Использованы Git 2.56.0.windows.4, SDK 10.0.300, .NET Desktop Runtime 8 x64, Python 3.15. Для повторения использовать новый пустой каталог вывода.

~~~powershell
git submodule update --init --recursive
dotnet test ShinraMeter.Tests -c Release
dotnet publish DamageMeter.UI -c Release -f net8-windows -r win-x64 --self-contained false -p:DebugType=portable -p:EmbedAllSources=false -p:CopyOutputSymbolsToPublishDirectory=false -o publish
dotnet run --project tools/Stats -c Release "-p:MeterDir=$pwd\publish"
python tools/package_meter.py publish ShinraMeter-x64-preview.zip
~~~

Для оригинала собрать отдельный клон на SHA из PROJECT_STATE.md командой dotnet build Tera.sln -c Release. Повторить publish без трёх параметров -p. Запустить упаковщик из develop с рабочим каталогом оригинала. Для смены DLL выполнить dotnet build tools/Stats -t:Rebuild -c Release с абсолютным параметром MeterDir и запустить dotnet tools/Stats/bin/Release/net8.0-windows/Stats.dll. ZIP содержит временные метки, побайтовое совпадение повторных сборок не проверено.
