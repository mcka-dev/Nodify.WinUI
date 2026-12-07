# Воспроизводимый граф Playground

`playground-1000.json` содержит 1 000 узлов. Половина из них использует вертикальные порты. Координаты лежат на сетке 480 DIP. Генератор использует seed `6027`. Файл можно открыть через команду **Load 1,000-node fixture** в меню Playground.

Формат версии 1 хранит массивы `nodes` и `edges`. Запись узла имеет вид `[vertical, title, x, y, input, output]`. Порт в `input` или `output` имеет поля `[title, shape, maxConnections]`. Формы 0, 1 и 2 соответствуют кругу, треугольнику и квадрату. Связь задается как `[outputNode, outputPort, inputNode, inputPort]`, где индексы начинаются с нуля.

Команда выгружает тот же граф непосредственно из генератора приложения.

```powershell
dotnet run --project Tests/Nodify.WinUI.ContractClient -c Release -- --write-playground-fixture Examples/Nodify.Playground.WinUI/Fixtures/playground-1000.json
```
