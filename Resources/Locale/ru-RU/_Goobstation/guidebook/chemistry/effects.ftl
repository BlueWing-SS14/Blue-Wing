reagent-effect-guidebook-deal-stamina-damage =
    { $chance ->
        [1] { $deltasign ->
                [1] Наносит
                *[-1] Восстанавливает
            }
        *[other]
            { $deltasign ->
                [1] наносить
                *[-1] восстанавливать
            }
    } { $amount } { $immediate ->
                    [true] мгновенного
                    *[false] отложенного
                  } урона выносливости

reagent-effect-guidebook-stealth-entities = Маскирует живых существ поблизости.

reagent-effect-guidebook-change-faction = Меняет фракцию существа на {$faction}.

reagent-effect-guidebook-mutate-plants-nearby = Случайным образом мутирует растения поблизости.

reagent-effect-guidebook-dnascramble = Перемешивает ДНК человека.

reagent-effect-guidebook-change-species = Превращает цель в {$species}.

reagent-effect-guidebook-change-species-random = Превращает цель в совершенно случайный вид.

reagent-effect-guidebook-immunity-modifier =
    { $chance ->
        [1] Изменяет
        *[other] изменять
    } скорость получения иммунитета на {NATURALFIXED($gainrate, 5)} и его силу на {NATURALFIXED($strength, 5)} не менее чем на {NATURALFIXED($time, 3)} сек.

reagent-effect-guidebook-disease-progress-change =
    { $chance ->
        [1] Изменяет
        *[other] изменять
    } прогресс болезней типа {$type} на {NATURALFIXED($amount, 5)}

reagent-effect-guidebook-disease-mutate = Мутирует болезни на {NATURALFIXED($amount, 4)}
