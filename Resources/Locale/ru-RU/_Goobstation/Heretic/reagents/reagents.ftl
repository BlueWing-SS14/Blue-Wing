reagent-name-eldritch = потусторонняя эссенция

reagent-desc-eldritch = Странная жидкость, которая попирает законы физики. Она заряжает энергией и исцеляет тех, кто способен видеть дальше этой хрупкой реальности, но крайне вредна для ограниченных умов.

reagent-name-crucible-soul = душа тигля

reagent-desc-crucible-soul = Ярко-оранжевая полупрозрачная жидкость. Позволяет проходить сквозь стены. По истечении действия вас телепортирует на изначальное место.

reagent-name-clarity = сумерки и рассвет

reagent-desc-clarity = Тусклая жёлтая жидкость. Кажется, что она мерцает через равные промежутки времени. Позволяет видеть сквозь стены и предметы.

reagent-name-marshal = раненый солдат

reagent-desc-marshal = Бесцветная тёмная жидкость. Повышает вашу физическую силу: чем сильнее вы ранены, тем яростнее ваши атаки и тем меньше урона вы получаете. Ваши ближние атаки восстанавливают здоровье и выносливость, но со временем вы получаете урон: чем вы здоровее, тем больше этого урона.

reagent-name-ether = эфир новорождённого

reagent-desc-ether = Густая зелёная жидкость, вызывающая тошноту. Полностью восстанавливает тело, а затем погружает вас в усиленный сон на целую минуту.

reagent-name-eldritch-rust = потусторонняя ржавчина

reagent-desc-eldritch-rust = Вязкая бурая жижа с комками.

entity-condition-guidebook-heretic-or-ghoul = цель является еретиком или гулём

entity-condition-guidebook-not-heretic-or-ghoul = цель не является еретиком или гулём

entity-condition-guidebook-environment-temperature = температура окружения
    { $invert ->
        [true] не ниже
        *[false] не выше
    } {$threshold} градусов

entity-condition-guidebook-has-body-part = цель
    { $invert ->
        [true] не имеет
        *[false] имеет
    } {$part}

entity-condition-guidebook-on-fire = цель
    { $invert ->
        [true] не горит
        *[false] горит
    }

reagent-effect-guidebook-has-status-effect =
    { $invert ->
        [true] нет статус-эффекта
        *[false] есть статус-эффект
    } «{$effect}»

entity-condition-guidebook-nullrod-protected = цель защищена нуль-жезлом

entity-condition-guidebook-nullrod-not-protected = цель не защищена нуль-жезлом

reagent-effect-guidebook-deconvert-ghoul = освобождает существо от превращения в гуля

reagent-physical-desc-eldritch = потусторонняя

reagent-physical-desc-crucible-soul = неземная

reagent-physical-desc-clarity = прозрачная

reagent-physical-desc-marshal = мучительная

reagent-physical-desc-ether = притупляющая

reagent-physical-desc-rusty = ржавая

flavor-complex-eldritch = Аг'хсж'сажэ'ш

flavor-complex-crucible-soul = будто что-то между мирами

flavor-complex-clarity = как глаза

flavor-complex-marshal = болезненный

flavor-complex-ether = освежающий

flavor-complex-rust = как гнилая медь

crucible-soul-effect-examine-message =
    {"["}color=#fb793a]{ CAPITALIZE(SUBJECT($ent)) } кажется не в себе.[/color]

wounded-solider-effect-examine-message = [color=#5e718e]{ CAPITALIZE(SUBJECT($ent)) } пребывает в состоянии неумирающего безумия.[/color]
