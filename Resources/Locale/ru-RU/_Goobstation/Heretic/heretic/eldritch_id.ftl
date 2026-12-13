eldritch-id-card-component-examine-inverted = Текущий эффект [color=yellow]инвертирован[/color]

eldritch-id-card-component-examine-message =
    Зачаровано Мансусом!
    Если применить ID к этому или применить этот ID к другому ID, он будет поглощён, и вы сможете скопировать его доступы.
    Если использовать его в руке, можно изменить его внешний вид.
    Если применить его к паре дверей, они свяжутся между собой. Войдя в одну дверь, вы окажетесь у другой, а язычники будут телепортированы к случайному шлюзу.
    Альт-клик по ID заставит его создавать инвертированные порталы, которые телепортируют вас на случайный шлюз на станции, а язычников — к пункту назначения.

eldritch-id-card-component-on-invert =
    { $inverted ->
      [true] теперь
      *[false] больше не
    } создаёт инвертированные разломы

eldritch-id-card-component-portal-inverted =
    портал { $inverted ->
             [true] инвертирован
             *[false] больше не инвертирован
           }

eldritch-id-card-component-invert = Инвертировать

eldritch-id-card-component-invert-message = Заставляет ID создавать инвертированные порталы, которые телепортируют вас на случайный шлюз на станции, а язычников — к пункту назначения, или наоборот.

eldritch-id-card-component-link-one = связь 1/2

eldritch-id-card-component-link-two = связь 2/2

lock-portal-component-clear-portals = Разорвать обе связи

lock-portal-component-examine-inverted = [color=yellow]инвертирован[/color]

lock-portal-component-examine-not-inverted = [color=yellow]не инвертирован[/color]

lock-portal-component-examine-message =
    Портал {$status}.
    Нажмите на него потусторонним ID, чтобы инвертировать.
    Альт-клик потусторонним ID удалит обе связи.
