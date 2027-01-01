# PROJECT GENESIS • Пропавший груз

**База** — `01-core.zip`, `cc2cc54c6e934daa77cc088edbf61ea4cc4b3647`. SHA совпал в комментарии ZIP, BASE.txt и GitHub (`Dizzelimon/PROJECT-GENESIS`). У семи файлов Stories03 из задания и StoryChecks/Program.cs после перевода CRLF в LF совпали Git blob SHA. При сверке `main` отставала от базы на 73 коммита, `integration/0.4.1` опережала на один. Проверки выполнены по архиву.

## Как воспроизвести

Это комплект для интеграции. Три новых файла C# лежат по относительным путям проекта. Все вставки, включая вызов тестов, находятся в `hooks.diff`. Ветка и ZIP требуют применения вставок и добавления общего типа. В ZIP нет второй копии `SocialRow05.cs`.

1. Распакуйте пакет поверх чистой копии `01-core.zip`. В ветке с пакетом этот шаг можно пропустить.
2. Из корня выполните команды ниже. Для Git с исходниками LF достаточно обычного `git apply`. В архиве исходники с CRLF, поэтому здесь настройка задана на одну команду.
3. Общий тип возьмите из `Shared` исходного архива по Contract.md. Если интегратор его уже добавил, пропустите копирование.

```sh
git -c core.autocrlf=true apply --check hooks.diff
git -c core.autocrlf=true apply hooks.diff
cp Shared/SocialRow05.cs Assets/Core/Stories03/SocialRow05.cs
dotnet run -c Release --project StoryChecks
dotnet run -c Release --project IntegrationChecks -- handoff
```

## Кто услышал и кого выбрал

В тестовой деревне с seed 7841 в 05:00 из обмена событий пришёл `TradeLost` на 12 единиц. Участники — торговец p/3 и свидетель p/4. В 06:00 p/4 передал обвинение p/5. Рядом оказался p/2, который не доверял рассказчику. Сам p/3 про обвинение не слышал. В 07:00 дело о грузе завершилось. В 08:00 при событии `Opened` понадобился помощник. У p/3 навык строительства 60, у p/4 он равен 52. Влияние у обоих 30.

| Сценарий | Вклад обвинения в оценку p/3 | Напарник из Thread03.other |
|---|---:|---|
| p/5 без личной новости либо с отключённой оценкой | 0 | p/3 |
| p/5 поверил, уверенность 83 | −16 | p/4 |
| p/2 сомневается, уверенность 45 | 0 | p/3 |
| p/5 получил опровержение от совета, уверенность 85 | 0 | p/3 |
| p/5 был в другом городе при опровержении и вернулся | −16 | p/4 |
| p/5 получил опровержение, сохранил обиду 98 | 0, отдельно −19 за обиду | p/4 |

Это сравнение альтернативных прогонов. При причине `raid` совет не снимает обвинение. При `frost` штатный `Hear` вызывает `Correct` в тот же час, что и `Relay`. Совет не пересматривает уже созданные пары. При обиде 98 до предела 100 оставалось два пункта. Теперь `Correct` снимает только эти два. Для старых записей без величины прибавки действует прежнее правило 12.

## Путь события и границы

- В полной игре `Frontier03/Freight.Lose03` передаёт `TradeLost` с участниками. В изолированной проверке `Feed03` подаёт этот сигнал через `Exchange03`. Далее работают штатные `AdvanceAge03 → Advance → Input → Lost`, в следующий час `Society → Relay` и `Hear`. В тесте событие открытия записывается через `World.Record`, как в `Simulation/Expansion.OpenBuilding`. Тест проверяет участника созданного дела. Саму перевозку и стройку этот сценарий не симулирует.
- У `Opened` нет второго участника. Утром `Ambient` вызывает `BeginPair05 → Counterpart("Build") → Begin`. Другой вход — `Local` для `Build` и `Work`. Готовые пары в `OtherFact` (включая `Founded`), в событиях с двумя участниками, `Feud`, `Triangle` и `Gossip` обходят новую оценку. Правила выбора родственников, свидетеля и судьи сохранены.
- До слушания штатно успевает один переход слуха. Для искажённого рассказа добавлен максимум один сомневающийся в том же городе на расстоянии до двух клеток от рассказчика. Уверенность рассчитывается по формуле Relay, порог сомнения — меньше 50. Сохраняются лимит восьми осведомлённых и очередь передачи. Новых бросков RNG нет.
- Оценка читает только личные версии из `Secret03.know`. Учитываются доступность, город, возраст, смерть, cooldown, навык и влияние. При равенстве выигрывает меньший числовой id. Без личных известий работает исходная оценка. Сомнение и полученное опровержение дают ноль за обвинение. Общий вердикт не меняет чужую версию.
- При уверенности от 50 риск равен `(confidence − 40) / 3 + caution / 25` с целочисленным делением. Общий дом уменьшает его на 4. Риск ограничен диапазоном 1…20, через сутки уменьшается вдвое с округлением вверх. После `expires` сообщение не учитывается. Для одного подозреваемого берётся сильнейший действующий штраф. В контексте личной новости отдельно вычитается пятая часть прежней обиды за вычетом прибавок Relay. Сравнение не вызывает Link, не меняет связи, RNG или историю.
- Только после успешного `Begin` при наличии альтернатив и доступной причины записывается одна личная страница. В ней `cause` ведёт к сообщению, `related` — к началу совместного дела. Вклад слуха вынесен отдельно от обиды. Когда прежний фаворит остался выбран, используется `cooperate`, когда уступил место — `avoid`. Текст в личной летописи называет выбранного помощника. В SocialRow05 поле `other` обозначает человека, которого касается причина.
- `Genesis.SocialRead05.Rows(world, viewer)` фильтрует сообщения по audience до выдачи. Публике из этих шести личных видов ничего не выдаётся. Публичный факт утраты и заседание остаются в Chronicle03. Имя свидетеля исключено из публичных ссылок заседания. Для решения требуется видимое исходное сообщение с теми же участниками и цепочкой. Источник скрывается, если его нет в доступном сообщении. Значение `truth` не читается. UI подключает интегратор.
- Необязательное поле `Page03.social05` сохраняет снимок уверенности, участников, вклад и фактическую прибавку обиды. XmlSerializer сохраняет его штатно. `Save.cs` и версия формата не меняются. Для старых страниц используется доступное личное знание, при утрате исходной уверенности выдаётся −1. Активные цепочки обвинений защищены от штатной обрезки. Если история уже удалена, оставшееся личное знание может влиять до истечения срока, но ссылка на отсутствующую причину не создаётся.

## Вывод проверок

Чистая копия архива, C# 9, .NET SDK 8.0.428, Linux x64. Оба процесса завершились с кодом 0. Unity не запускалась.

```text
$ dotnet run -c Release --project StoryChecks
PASS Social05 TradeLost -> Opened: p/5 83/100 (-16) -> p/4; control/off p/3; p/2 45/100 -> p/3
PASS Social05 correction -> p/3; missed council / prior spite 98 -> p/4; privacy, replay, UI and duplicate tick
PASS Social05 availability, death, move, expiry, order, legacy, archive, pure Build/Work with 12 ties
PASS Social05 fixed pair, blocked Begin, missing evidence, redaction and archive privacy
PASS World envelope, testimony order, duplicate, DTD, backup and future slot
PASS winter x8 incl. save at each hour and duplicate delivery
PASS original v1 and v2 fixtures
PASS 16 families, broken roles, references, cycles and unreachable paths rejected
PASS controlled casts=90 distinct=90 repeats=0 mean=458.0 min
prevented=15 reform=6 rift=11 challenge=15 accord=22 strike=9 pledge=9 mutiny=2 quell=1
PASS simultaneous deaths, single succession, regency and maturity
PASS alliance collapse, cancelled negotiations, captive authority, federation and secession
PASS forced diplomacy paths, mobilization, supply refusal, occupation, settlement, ceasefire priority
PASS personal vs public, hidden edges, read-only cards and writer
PASS distorted evidence, correction, embargo, old delivery, unknown signal and archive
PASS no confidence and staged debate replay
PASS replay seed=7841 people=28 x1=x20 with restart, 4320 ticks

$ dotnet run -c Release --project IntegrationChecks -- handoff
strips field=8 8@-54, -22 + 9@-59, -22 grain=31
mortality calendar=12 p/11 threshold=72 day=1 cause=старость
mortality calendar=360 p/11 threshold=72 day=1 cause=старость
home p/15 4->138@-66, -52 order=1800 opened=1991 mayor=27->19
gate -70, -43 segments=24 time=2040
PASS joint
```
