# PROJECT GENESIS • 0.2.0 • Род и времена года

Ветка A развивает одну деревню в детальной симуляции. База GitHub — fdaed2daacb20bc7954da1a00a6c7898df151088. Для запуска ядра из корня проекта нужен .NET SDK 8. Код симуляции остаётся в сборке Genesis.Core без UnityEngine.

## Проверка

```sh
dotnet run -c Release --project Checks
dotnet run -c Release --project Checks -- long
```

Первая команда выполняет обычный набор тестов. Вторая запускает сорок лет на seed 7841 и три дополнительных десятилетних прогона. Доступны короткие проверки с аргументами calendar, family и climate. По-прежнему можно передать seed и путь к PLY для проверки геометрии.

## Время и сохранения

- В новых мирах 12 суток на год, по три на сезон. Каждый шаг равен минуте. При 8 шагах в секунду и ускорении ×20 шестнадцать лет занимают 28 минут 48 секунд, если игра успевает выполнять шаги. Рабочие задачи по-прежнему занимают минуты. Год основания имеет номер 100.
- Для v1 сохранён календарь на 360 дней. Возраст считается в календаре самого жителя. Отрицательные даты до основания учитываются с округлением вниз. У умерших возраст фиксируется.
- Fixture в Checks/Fixtures получена в исходной 0.1.0 после 18 шагов с начальной минуты 390 на seed 7841 при населении 20. Это исходные байты GZip в Base64. При импорте списки прежних соседей по дому сохраняются отдельно. Связи родителей не выводятся из адреса. У прежних умерших без точной даты используется день импорта.
- Чтение v1 не меняет исходный файл. При первом сохранении в тот же слот исходник также копируется в .v1. При последующей записи работает .bak. Для будущей версии загрузка и запись завершаются ошибкой без молчаливого отката на старый мир. В 0.1.0 три одновременно начатые стройки могли рассчитывать на одни материалы. При миграции такой строитель сохраняет место и ждёт поставки до четырёх игровых часов, затем перепланирует работу.
- Рекомендуется хранить отдельную копию мира перед переключением веток. Старая программа не понимает v2. Промежуточные коммиты ветки разработки не являются публичными форматами сохранений.

## Семья и занятия

Адрес дома, родители, опека, партнёр и привязанность хранятся независимо. Учитываются прямые предки и общие родители или бабушки и дедушки. Союз могут создать взрослые от 18 лет после знакомства. Внешность и склонности наследуются с вариативностью. Рождение зависит от здоровья, запасов и возраста. Для первых опытов установлены предел в четыре ребёнка у матери и интервал от двух до четырёх лет. Срок жизни от старости детерминирован для каждого ID в диапазоне 64–86 лет. Истощение и обезвоживание могут привести к более ранней смерти.

До шести лет ребёнка кормят дома. Позднее он посещает занятия у доступного взрослого, а с шестнадцати выбирает ремесло по опыту и склонности. Учитель и ученик получают запись о наставничестве. В деревне с нехваткой специалистов возможна переквалификация. Частное наследство пока представлено семейными реликвиями. Общинные материалы возвращаются на склад. Умершие остаются идентифицируемыми по ID, при этом освобождаются жильё, работа, маршруты и активные связи. Прошлые события ограничены 32 записями на человека и 360 на деревню. Архив родословной растёт с числом прожитых поколений.

## Производство и погода

- Урожай доходит до амбара в инвентаре. Семенной резерв защищён от помола. Шесть единиц зерна дают шесть единиц муки, из них выпекают двенадцать порций. Готовая еда включает также молоко. Норма питания меняется в дефицит. Порча зависит от температуры. Вместимость амбара определяет целевой запас и потребность в строительстве, это мягкая граница.
- Две единицы древесины и две камня дают 24 применения инструмента. При наличии инструмента длительность подходящего задания снижается на четверть с целочисленным округлением. По завершении списывается износ. Работа вручную остаётся доступной. Расход топлива зависит от числа домов и холода.
- Деревня ищет участок под дом, поле или амбар, проверяет уклон, воду, предыдущие резервы, пути жителей и доступность всех входов. За один раз планируется одна новая площадка в пределах восьми колец участков. Локальная сетка поиска пути расширяется вместе с поселением. Для каждой из четырёх стадий стройки нужны четыре древесины и два камня.
- Состояния Clear, Rain, Snow, Fog и Storm используют отдельную последовательность случайных чисел. Время следующей смены, температура, влажность и состояние генератора сохраняются. Риск болезни растёт при нехватке топлива в холод. Прогноз не зависит от камеры и числа жителей. Модель региональная, без распространения воздушных фронтов.

## Соглашение с веткой B

Подключение выполняется в integration/0.2 после готовности обеих веток. До этого основной UI 0.1.0 использует прежний календарь на 360 дней и не показывает все поля, хотя ядро уже считает новые даты. Для карточек берите ID из World.Citizen, включая записи умерших. Не индексируйте массивы по ID. Интерфейс не должен менять симуляцию или вызывать World.Roll.

| Поле PresentationFrame | Что читать из World w и Person p |
| --- | --- |
| season, year, dayOfYear, daysPerYear | w.Season, w.YearAt(w.Day), w.Ordinal(w.Day), w.daysPerYear. Сезон и день отсчитываются с нуля, для вывода дня прибавьте единицу. |
| weatherKey, intensity | w.weather.kind.ToString(), w.weather.Intensity |
| ageYears | Для каждого p запишите p.Age(w.Day) по p.id |
| parentIds, childIds, partnerId | p.motherId и p.fatherId без нулей, копия p.childIds, p.partnerId |
| decisionReason, skillSummary | p.decisionReason, p.SkillSummary(ru) |
| villageSummary, stockLines | w.VillageSummary(ru), w.StockLines(ru) |

Для хроники используйте w.DayAtMinute(entry.when) с тем же годом и порядковым днём. Отдельно доступны p.mentorId, p.guardianId, p.formerHousehold, p.deathDay, p.heirId, p.cause, p.lessons, p.nextTask, p.grain, p.routeLength, p.decisionUtility и h.planned. Для ребёнка введён Job.Child. Дополнительные состояния ActionKind — Care, Learn, Mill, Bake, Forge. После интеграции проверьте, как показываются эти действия, поклажа с зерном, пустое жильё, умершие в летописи и даты старого мира. Не создавайте дополнительный таймер. Прежняя точка входа Life.Tick сохраняется.

## Результаты контрольной версии A

Тестовая среда — Linux, .NET SDK 8.0.408, конфигурация Release. Время и память зависят от среды. Счётчик heapMiB получен через GC.GetTotalMemory(true). Это срез управляемой памяти тестового процесса. Видеопамять не измерялась. Код из Assets/Core и текущего Assets/View дополнительно прошёл компиляцию под .NET Standard 2.1 со справочными сборками UnityEngine.Modules 2021.3.33. Импорт в редактор Unity 6.3, шейдеры, Windows Player и будущий интерфейс команды B здесь не проверялись.

| Seed | Лет | В начале → в конце | Рождений | Смертей | Самое большое изменение за сутки | Часов с запасом еды менее трёх порций на человека |
| --- | ---: | --- | ---: | ---: | ---: | ---: |
| 7841 | 40 | 28 → 52 | 43 | 19 | 2 | 0 |
| 3559 | 10 | 20 → 33 | 13 | 0 | 1 | 0 |
| −313 | 10 | 40 → 71 | 32 | 1 | 2 | 7 |
| 2027 | 10 | 28 → 47 | 19 | 0 | 2 | 0 |

За эти четыре прогона не вымерло ни одно поселение. При ежечасной выборке пустого склада не наблюдалось. Все 20 зарегистрированных смертей были от старости. На seed −313 поселение быстро выросло и потребовало 18 новых построек. В базовом сорокалетнем сценарии на исходе живы 9 основателей, 16 их детей и 27 внуков. Ина Бьёрк, жительница №55, прошла 167 уроков, стала земледельцем и получила прозвище «Золотой колос». Её мать — Роза Бьёрк, одна из детей Ины — Роза Речник. Это вывод симуляции, имена не заданы тестом.

В контролируемой проверке на три дня погода намеренно зафиксирована. При +18 °C собрано 415 единиц зерна, при −12 °C — 24. В мороз жители выбрали 92 экстренные задачи. В обоих случаях выжили все 40 человек. Отдельные прогоны без вмешательства приведены выше. Эти выборки не гарантируют долгосрочный баланс на всех картах.

### Обычный набор проверок

```text
PASS v1 seed 7841: 11 claims, ages, migration, backup, v99 refusal and 12-day calendar
PASS family, close kin, birth, guardianship, inheritance and death archive
PASS last portion, emergency interruption, invalid target and observer independence
season 18 C: harvested=415, food=360, fuel=25, shortage hours=0, emergency shifts=0, alive=40
season -12 C: harvested=24, food=84, fuel=72, shortage hours=29, emergency shifts=92, alive=40
PASS independent weather for a full year and controlled frost comparison
PASS 16 biomes, 76012 different heights, 2016 halo comparisons, 80 descending rivers
PASS 1525 real chunk meshes, cap 25 + 4 jobs, GC samples 4.1/7.8 MiB, return state identical
PASS 10 days, residents=20, dead=0, actions=17, built=3, food=211, wood=25, stone=42, work=339, nicknames=2, tick wall time=55ms
PASS 10 days, residents=28, dead=0, actions=17, built=3, food=291, wood=33, stone=58, work=445, nicknames=1, tick wall time=103ms
PASS 10 days, residents=40, dead=0, actions=17, built=5, food=404, wood=49, stone=81, work=625, nicknames=0, tick wall time=108ms
PASS 10 days, residents=100, dead=0, actions=17, built=9, food=366, wood=146, stone=202, work=1764, nicknames=7, tick wall time=269ms
PASS file roundtrip, 5200 further ticks byte-identical, damaged primary recovered from backup
PASS pause + x1 x2 x5 x10 x20 identical after 5760 ticks
PASS 30 additional founding seeds × 3 days, 957 names unique within villages
```

### Длительные проверки

Показатель work в строках RESULT учитывает завершённые доставки. В обычном наборе work суммирует производственные действия жителей. Ежедневно проверяются родство, сохранность записей о рождении, занятость, брони, жильё и ID. В середине каждого прогона следующие сутки после загрузки сравниваются с непрерывной симуляцией побайтно.

```text
seed=7841 day=60 alive=36 born=8 deaths=0 living-gen:0=28/1=8 buildings=6 food=353 care=1086 lessons=0 shifts=0 heapMiB=0.48
seed=7841 day=120 alive=42 born=14 deaths=0 living-gen:0=28/1=14 buildings=8 food=287 care=3003 lessons=250 shifts=0 heapMiB=0.57
seed=7841 day=180 alive=43 born=16 deaths=1 living-gen:0=27/1=16 buildings=9 food=299 care=4403 lessons=1068 shifts=0 heapMiB=0.62
seed=7841 day=240 alive=41 born=16 deaths=3 living-gen:0=25/1=16 buildings=9 food=330 care=4655 lessons=2075 shifts=0 heapMiB=0.64
seed=7841 day=300 alive=44 born=22 deaths=6 living-gen:0=22/1=16/2=6 buildings=10 food=309 care=5524 lessons=2614 shifts=0 heapMiB=1.92
seed=7841 day=360 alive=51 born=31 deaths=8 living-gen:0=20/1=16/2=15 buildings=12 food=464 care=7476 lessons=2906 shifts=0 heapMiB=1.96
seed=7841 day=420 alive=55 born=40 deaths=13 living-gen:0=15/1=16/2=24 buildings=14 food=406 care=9917 lessons=3666 shifts=0 heapMiB=1.05
seed=7841 day=480 alive=52 born=43 deaths=19 living-gen:0=9/1=16/2=27 buildings=14 food=418 care=11839 lessons=4936 shifts=1 heapMiB=1.07
RESULT 7841 years=40 range=28..56 largestDailyChange=2 shortageHours=0 emptySamples=0 deaths[старость=19] ms=5822 lessons=4936 work=6278 interruptions=9
Line: Мастерица Роза Бьёрк «Золотой колос» -> Мастерица Ина Бьёрк «Золотой колос» (id 55, 167 lessons, Земледелец) -> Роза Речник
seed=3559 day=60 alive=26 born=6 deaths=0 living-gen:0=20/1=6 buildings=4 food=252 care=822 lessons=0 shifts=0 heapMiB=0.71
seed=3559 day=120 alive=33 born=13 deaths=0 living-gen:0=20/1=13 buildings=6 food=151 care=2647 lessons=184 shifts=0 heapMiB=0.78
RESULT 3559 years=10 range=20..33 largestDailyChange=1 shortageHours=0 emptySamples=0 deaths[] ms=831 lessons=184 work=1081 interruptions=0
seed=-313 day=60 alive=60 born=20 deaths=0 living-gen:0=40/1=20 buildings=13 food=608 care=2423 lessons=0 shifts=0 heapMiB=0.95
seed=-313 day=120 alive=71 born=32 deaths=1 living-gen:0=39/1=32 buildings=18 food=712 care=7287 lessons=531 shifts=0 heapMiB=1.10
RESULT -313 years=10 range=40..71 largestDailyChange=2 shortageHours=7 emptySamples=0 deaths[старость=1] ms=1957 lessons=531 work=2729 interruptions=9
seed=2027 day=60 alive=38 born=10 deaths=0 living-gen:0=28/1=10 buildings=7 food=380 care=1369 lessons=0 shifts=0 heapMiB=0.79
seed=2027 day=120 alive=47 born=19 deaths=0 living-gen:0=28/1=19 buildings=11 food=477 care=4164 lessons=313 shifts=0 heapMiB=0.88
RESULT 2027 years=10 range=28..47 largestDailyChange=2 shortageHours=0 emptySamples=0 deaths[] ms=901 lessons=313 work=1456 interruptions=4
```
