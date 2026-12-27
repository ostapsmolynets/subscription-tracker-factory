# Обмеження фабрики

Відповідальний за всі обмеження: власник репозиторію. Команди в проєкті немає.

| Обмеження | Механізм | Чи перевірено відмову |
| --- | --- | --- |
| Вимоги погоджує людина | SHA картки у `factory/approval.json` | [Так](../evidence/safety-stops.md) |
| Кожне правило має прихований тест | Перевірка перед запуском у `factory/Checker.cs` | [Так](../evidence/safety-stops.md) |
| Агент змінює лише C#-файли продукту | Етап `scope` у `factory/Checker.cs` | [Так](../evidence/safety-stops.md) |
| Тести, фабрика та CI захищені від незакомічених змін | Перевірка Git перед запуском | [Так](../evidence/safety-stops.md) |
| Агент не бачить прихованих тестів | Окрема папка, режим `--restricted` | [Так](../evidence/isolation-probe.md) |
| Не більше 2 спроб | `MaxAttempts` у `factory/AgentRun.cs` | [Так, з імітацією агента](../runs/20261227-213538-rehearsal-false-done/summary.json) |
| Обмеження часу, зазвичай 10 хв на спробу | Примусове завершення процесу | [Так, з лімітом 5 с](../runs/20261227-213538-rehearsal-slow/summary.json) |
| Не більше $2 на спробу | `--max-budget-usd` у Claude Code | Ні |
| Ручна зупинка | Файл `STOP` | [Так](../evidence/safety-stops.md) |
| Без звіту немає приймання | `factory accept` | [Так](../evidence/human-acceptance.md) |
| Приймання діє лише для однієї версії | `factory verify` | [Так](../evidence/human-acceptance.md) |
| Агент не має shell, мережі та MCP | Набір інструментів у `factory/AgentRun.cs` | Частково: у переліку агента їх немає, спроби виходу в мережу не було |
