alerts-mood-name = Настроение
alerts-mood-desc = Нажмите, чтобы понять, что на него влияет.

mood-show-level = Настроение { $level }.
mood-show-empty = Ничего особенного не происходит.
mood-show-positive = [color=#93B889]{ $text }[/color]
mood-show-negative = [color=#D0604F]{ $text }[/color]

mood-level-1 = хуже некуда
mood-level-2 = ужасное
mood-level-3 = плохое
mood-level-4 = так себе
mood-level-5 = обычное
mood-level-6 = неплохое
mood-level-7 = хорошее
mood-level-8 = отличное
mood-level-9 = великолепное

mood-effect-starving = Хочется есть.
mood-effect-parched = Хочется пить.
mood-effect-health-light = Ссадины ноют.
mood-effect-health-moderate = Раны болят, трудно думать о чём-то ещё.
mood-effect-health-heavy = Всё тело разрывается от боли.
mood-effect-handcuffed = Руки скованы.
mood-effect-on-fire = Я горю!
mood-effect-cream-pied = Лицо в креме. Очень смешно.
mood-effect-attacked = На меня недавно напали.
mood-effect-defeated = Меня избили, и это не забыть.
mood-effect-victorious = Последняя драка осталась за мной.
mood-effect-witnessed-death = На моих глазах кто-то умер.
mood-effect-suffocating = Нечем дышать!
mood-effect-slipped = Падать на ровном месте обидно.
mood-effect-vomited = Меня недавно стошнило.
mood-effect-hugged = Объятия согревают.
mood-effect-pet-animal = Погладить кого-нибудь всегда приятно.
mood-effect-ethanol = Выпивка притупляет заботы.
mood-effect-narcotic = Мир стал мягче и ярче.
mood-effect-psicodine = Тревоги отступили.
mood-effect-happiness = Счастье переполняет меня.
mood-effect-tasty-meal = Вкусная еда греет душу.
mood-effect-real-meat = Настоящее мясо! Такое бывает только по праздникам.
mood-effect-synth-meat = Синт-мясо. Почти похоже на еду.
mood-effect-nutrient-paste = Сыто и тошно. Это точно была еда?
mood-effect-tasty-snack = Перекус пришёлся кстати.
mood-effect-tasty-drink = Напиток был отличный.
mood-effect-awful-food = Во рту мерзкий привкус.
mood-effect-music = Играет приятная музыка.
mood-effect-rested = Сон в кровати прибавил сил.
mood-effect-smoking = Курение успокаивает.
mood-effect-plushie = Плюшевая игрушка утешает.
mood-effect-saved-life = Удалось вернуть кого-то к жизни!
mood-effect-revived = Меня вернули с того света.

entity-effect-guidebook-mood = { $positive ->
    [true] { $chance ->
        [1] Улучшает
       *[other] улучшают
    }
   *[false] { $chance ->
        [1] Ухудшает
       *[other] ухудшают
    }
} настроение

mood-thought = «{ $thought }»

mood-thought-bad-person-1 = { CAPITALIZE(SUBJECT($target)) } меня { CONJUGATE-BASIC($target, "раздражают", "раздражает") }.
mood-thought-bad-person-2 = Ну вот, опять { $target }.
mood-thought-bad-person-3 = Почему { $target } так { CONJUGATE-BASIC($target, "смотрят", "смотрит") } на меня?
mood-thought-bad-person-4 = Глаза бы мои { OBJECT($target) } не видели.
mood-thought-bad-person-5 = { $target } явно что-то { CONJUGATE-BASIC($target, "замышляют", "замышляет") }.
mood-thought-bad-person-6 = Если { $target } сейчас { CONJUGATE-BASIC($target, "заговорят", "заговорит") } со мной, я не выдержу.
mood-thought-bad-person-7 = Что { SUBJECT($target) } вообще здесь { CONJUGATE-BASIC($target, "делают", "делает") }?
mood-thought-bad-person-8 = Сил нет ни с кем говорить, а тут ещё { $target }.
mood-thought-bad-person-9 = От одного { OBJECT($target) } вида тошно.
mood-thought-bad-person-10 = Пусть { $target } { CONJUGATE-BASIC($target, "идут", "идёт") } своей дорогой.

mood-thought-bad-corpse-1 = Вот так всё и заканчивается.
mood-thought-bad-corpse-2 = { $target }... А кто следующий?
mood-thought-bad-corpse-3 = Не хочу на это смотреть.
mood-thought-bad-corpse-4 = И никому нет дела.

mood-thought-bad-place-1 = Эти стены давят.
mood-thought-bad-place-2 = Когда же закончится эта смена...
mood-thought-bad-place-3 = Гул вентиляции сводит с ума.
mood-thought-bad-place-4 = Здесь всё какое-то серое.
mood-thought-bad-place-5 = Всё валится из рук.
mood-thought-bad-place-6 = Оставьте меня в покое.
mood-thought-bad-place-7 = Даже свет здесь мерзкий.
mood-thought-bad-place-8 = И кто вообще соглашается работать на этой станции?

mood-thought-good-person-1 = Приятно, что { $target } рядом.
mood-thought-good-person-2 = { $target } сегодня хорошо { CONJUGATE-BASIC($target, "выглядят", "выглядит") }.
mood-thought-good-person-3 = { CAPITALIZE(SUBJECT($target)) } мне { CONJUGATE-BASIC($target, "нравятся", "нравится") }.
mood-thought-good-person-4 = Похоже, { $target } { CONJUGATE-BASIC($target, "знают", "знает") } своё дело.
mood-thought-good-person-5 = О, { $target }! Надо бы поздороваться.
mood-thought-good-person-6 = Пока { $target } рядом, всё будет в порядке.
mood-thought-good-person-7 = В такой компании и смена проходит быстрее.
mood-thought-good-person-8 = Интересно, как { $target } { CONJUGATE-BASIC($target, "поживают", "поживает") }.

mood-thought-good-corpse-1 = Надо отнести { OBJECT($target) } к врачам. Ещё не поздно.
mood-thought-good-corpse-2 = Держись, { $target }. Мы что-нибудь придумаем.
mood-thought-good-corpse-3 = Врачи и не таких поднимали.

mood-thought-good-place-1 = А здесь, оказывается, уютно.
mood-thought-good-place-2 = Хорошая сегодня смена.
mood-thought-good-place-3 = Даже гул вентиляции сегодня звучит приятно.
mood-thought-good-place-4 = Всё получится.
mood-thought-good-place-5 = Хочется сделать что-нибудь полезное.
mood-thought-good-place-6 = Давно не было так спокойно.
