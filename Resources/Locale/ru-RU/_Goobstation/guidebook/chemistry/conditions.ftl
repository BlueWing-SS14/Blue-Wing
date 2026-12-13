reagent-effect-condition-guidebook-stamina-damage-threshold =
    { $max ->
        [2147483648] у цели не меньше {NATURALFIXED($min, 2)} урона выносливости
        *[other] { $min ->
                    [0] у цели не больше {NATURALFIXED($max, 2)} урона выносливости
                    *[other] у цели от {NATURALFIXED($min, 2)} до {NATURALFIXED($max, 2)} урона выносливости
                 }
    }

reagent-effect-condition-guidebook-unique-bloodstream-chem-threshold =
    { $max ->
        [2147483648] { $min ->
                        [1] в крови есть не менее {$min} реагента
                        *[other] в крови есть не менее {$min} реагентов
                     }
        [1] { $min ->
               [0] в крови есть не более {$max} реагента
               *[other] в крови от {$min} до {$max} реагентов
            }
        *[other] { $min ->
                    [-1] в крови не более {$max} реагентов
                    *[other] в крови от {$min} до {$max} реагентов
                 }
    }

reagent-effect-condition-guidebook-typed-damage-threshold = у цели не больше { $changes } урона
