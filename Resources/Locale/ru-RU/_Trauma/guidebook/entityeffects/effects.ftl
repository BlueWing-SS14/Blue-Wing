entity-effect-guidebook-delete-entity = {$chance ->
    [1] удаляет
    *[other] удалять
} цель

entity-effect-guidebook-force-equip-clothing = {$chance ->
    [1] принудительно надевает
    *[other] принудительно надевать
} {A($name)} на {$slot} цели

entity-effect-guidebook-part-add-slot = {$chance ->
    [1] добавляет
    *[other] добавлять
} слот «{$slot}» в часть тела цели

entity-effect-guidebook-insert-new-organ = {$chance ->
    [1] вставляет
    *[other] вставлять
} орган «{$organ}» в часть тела цели

entity-effect-guidebook-add-to-chemicals = { $chance ->
    [1] { $deltasign ->
            [1] Добавляет
            *[-1] Убирает
        }
    *[other]
        { $deltasign ->
            [1] добавлять
            *[-1] убирать
        }
} {NATURALFIXED($amount, 2)} ед. «{$reagent}» { $deltasign ->
    [1] в раствор
    *[-1] из раствора
}

entity-effect-guidebook-make-traitor = { $chance ->
    [1] делает
    *[other] делать
} цель предателем

entity-effect-guidebook-infect-disease = { $chance ->
    [1] заражает
    *[other] заражать
} цель болезнью «{$disease}»

entity-effect-guidebook-add-marking = { $chance ->
    [1] добавляет
    *[other] добавлять
} цели отметину «{$marking}»

entity-effect-guidebook-remove-marking = { $chance ->
    [1] убирает
    *[other] убирать
} у цели отметину «{$marking}»

entity-effect-guidebook-speak = Вызывает невольную речь

entity-effect-guidebook-scale-entity = Меняет масштаб цели по осям X и Y с коэффициентами {$x} и {$y}

entity-effect-guidebook-attack-self = {$chance ->
    [1] заставляет
    *[other] заставлять
} цель {$canUse ->
    [true] атаковать
    *[false] ударить
} саму себя

entity-effect-guidebook-attack-others = {$chance ->
    [1] заставляет
    *[other] заставлять
} цель атаковать случайный предмет поблизости

entity-effect-guidebook-start-use-delay = {$chance ->
    [1] запускает
    *[other] запускать
} задержку использования «{$id}» у цели

entity-effect-guidebook-part-remove-slot = {$chance ->
    [1] убирает
    *[other] убирать
} слот «{$slot}» из части тела цели

entity-effect-guidebook-remove-part = {$chance ->
    [1] отсоединяет
    *[other] отсоединять
} часть тела от тела

entity-effect-guidebook-set-standing = {$chance ->
    [1] заставляет
    *[other] заставлять
} цель {$standing ->
    [true] встать
    *[other] упасть
}

entity-effect-guidebook-relay-random-part = для случайной части тела: {$effect}

entity-effect-guidebook-nothing = ничего никогда не {$chance ->
    [1] происходит
    *[other] происходит
}

entity-effect-guidebook-scramble-dna = {$chance ->
    [1] перемешивает
    *[other] перемешивать
} мутации цели

entity-effect-guidebook-move-organ = {$chance ->
    [1] перемещает
    *[other] перемещать
} орган цели «{$organ}» в «{$dest}»

entity-effect-guidebook-heal-bone-damage = { $chance ->
     [1] лечит
     *[other] лечить
} {NATURALFIXED($amount, 2)} ед. костного урона

entity-effect-guidebook-random-polymorph = {$chance ->
    [1] случайно превращает
    *[other] случайно превращать
} цель

entity-effect-paint-target-guidebook-text = {$chance ->
    [1] красит
    *[other] красить
} цель

entity-effect-guidebook-relay-mutated = для существа-цели: {$effect}

entity-effect-guidebook-relay-puller = для существа, тянущего цель: {$effect}

entity-effect-guidebook-remove-snares = {$chance ->
    [1] снимает
    *[other] снимать
} путы с цели

entity-effect-guidebook-revert-polymorph = {$chance ->
    [1] отменяет
    *[other] отменять
} превращение цели
