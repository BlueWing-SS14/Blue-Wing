ent-BaseBankAtm = банкомат
    .desc = Позволяет вносить, снимать и переводить кроны с личного банковского счёта.
ent-BankAtm = { ent-BaseBankAtm }
    .desc = { ent-BaseBankAtm.desc }
ent-BankAtmWallmount = { ent-BaseBankAtm }
    .desc = { ent-BaseBankAtm.desc }
    .suffix = Настенный
ent-BankAtmMachineCircuitboard = банкомат (машинная плата)
    .desc = Печатная плата банкомата.
ent-BankCartridge = картридж «Банк»
    .desc = Программа для управления личным банковским счётом.
ent-BaseBWCrown = кроны
    .desc = Наличные деньги. Принимаются банкоматами и банковской программой КПК.
ent-BWCrown = { ent-BaseBWCrown }
    .desc = { ent-BaseBWCrown.desc }
    .suffix = 1
ent-BWCrown10 = { ent-BWCrown }
    .desc = { ent-BWCrown.desc }
    .suffix = 10
ent-BWCrown100 = { ent-BWCrown }
    .desc = { ent-BWCrown.desc }
    .suffix = 100
ent-BWCrown1000 = { ent-BWCrown }
    .desc = { ent-BWCrown.desc }
    .suffix = 1000
ent-BWCrown10000 = { ent-BWCrown }
    .desc = { ent-BWCrown.desc }
    .suffix = 10000

stack-bw-crown = кроны

bank-program-name = Банк
bank-atm-title = Банкомат
bank-atm-model = БАНКОМАТ НТ-24

bank-ui-no-account = Счёт не найден
bank-ui-account = Счёт
bank-ui-balance = Баланс
bank-ui-salary = За смену
bank-ui-credits = { $amount } кр.
bank-ui-deposit = Внести
bank-ui-withdraw = Снять
bank-ui-transfer = Перевести
bank-ui-target = Номер счёта получателя
bank-ui-amount = Сумма
bank-ui-all = Всё
bank-ui-held = В руке: { $amount }
bank-ui-available = Доступно: { $amount }
bank-ui-confirm-deposit = Внести на счёт
bank-ui-confirm-withdraw = Выдать наличные
bank-ui-confirm-transfer = Отправить перевод
bank-ui-status-ready = Подтвердите операцию
bank-ui-status-fee = Комиссия { $fee }, итого { $total }
bank-ui-status-fee-war = Военная комиссия { $fee }, итого { $total }
bank-ui-status-amount = Введите сумму
bank-ui-status-target = Введите номер счёта
bank-ui-status-self = Указан ваш счёт
bank-ui-status-funds = Недостаточно средств
bank-ui-status-no-cash = Возьмите кроны в руку
bank-ui-status-not-enough-cash = Недостаточно наличных
bank-ui-slot-empty = Нет наличных
bank-ui-slot-tooltip = Внести все кроны из руки

bank-lobby-balance = Баланс: { $amount }

bank-no-account = У вас нет банковского счёта.
bank-invalid-amount = Неверная сумма.
bank-busy = Банк ещё обрабатывает прошлую операцию.
bank-operation-failed = Банк не смог провести операцию.
bank-insufficient-funds = Недостаточно средств.
bank-no-cash = У вас в руках нет крон.
bank-not-enough-cash = У вас в руках нет столько крон.
bank-deposit-success = Внесено { $amount } кр.
bank-withdraw-success = Снято { $amount } кр. Комиссия: { $fee } кр.
bank-transfer-self = Нельзя перевести кроны на свой же счёт.
bank-transfer-own = Переводы между счетами одного владельца запрещены.
bank-transfer-unavailable = Счёт получателя не может принять перевод.
bank-transfer-success = Переведено { $amount } кр. на счёт { $account }. Комиссия: { $fee } кр.
bank-transfer-received = Получено { $amount } кр. со счёта { $account }.

bank-advance = Вам выдан аванс: { $amount } кр. Его нельзя снять или перевести, а в конце смены корпорация удержит его из зарплаты.
bank-money-given = На ваш счёт зачислено { $amount } кр. от Центрального командования.

cmd-givemoney-desc = Зачисляет кроны на счёт персонажа, за которого сейчас играет игрок.
cmd-givemoney-help = Использование: givemoney <игрок> <сумма>
cmd-givemoney-hint-amount = <сумма>
cmd-givemoney-no-account = У игрока { $player } сейчас нет персонажа с банковским счётом.
cmd-givemoney-success = Игроку { $player } на счёт { $account } зачислено { $amount } кр. Баланс: { $balance } кр.

bank-payslip-wrap = [font="Monospace" size=12]{ $message }[/font]
bank-payslip-title = РАСЧЁТНЫЙ ЛИСТОК
bank-payslip-earned = { $share ->
    [100] Начислено за смену
   *[other] Начислено за { $share }% смены
}
bank-payslip-advance = Возврат аванса
bank-payslip-oxygen = Кислород
bank-payslip-bed = Койко-место
bank-payslip-uniform = Износ униформы
bank-payslip-loyalty = Взнос лояльности
bank-payslip-total = К выплате
bank-payslip-balance = Баланс
