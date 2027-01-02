stack-bw-crown = crown

bank-program-name = Bank
bank-atm-title = ATM
bank-atm-model = NT-24 ATM

bank-ui-no-account = Account not found
bank-ui-account = Account
bank-ui-balance = Balance
bank-ui-salary = Per shift
bank-ui-credits = { $amount } cr.
bank-ui-deposit = Deposit
bank-ui-withdraw = Withdraw
bank-ui-transfer = Transfer
bank-ui-target = Recipient's account number
bank-ui-amount = Amount
bank-ui-all = All
bank-ui-held = In hand: { $amount }
bank-ui-available = Available: { $amount }
bank-ui-confirm-deposit = Deposit cash
bank-ui-confirm-withdraw = Dispense cash
bank-ui-confirm-transfer = Send transfer
bank-ui-status-ready = Confirm the operation
bank-ui-status-fee = Fee { $fee }, total { $total }
bank-ui-status-fee-war = Wartime fee { $fee }, total { $total }
bank-ui-status-amount = Enter the amount
bank-ui-status-target = Enter the account number
bank-ui-status-self = This account is your own
bank-ui-status-funds = Insufficient funds
bank-ui-status-no-cash = Hold crowns in your hand
bank-ui-status-not-enough-cash = Not enough cash
bank-ui-slot-empty = No cash
bank-ui-slot-tooltip = Deposit all crowns from your hand

bank-lobby-balance = Balance: { $amount }

bank-no-account = You do not have a bank account.
bank-invalid-amount = Invalid amount.
bank-busy = The bank is still processing your last request.
bank-operation-failed = The bank could not process the operation.
bank-insufficient-funds = Insufficient funds.
bank-no-cash = You are not holding any crowns.
bank-not-enough-cash = You are not holding that many crowns.
bank-deposit-success = Deposited { $amount } cr.
bank-withdraw-success = Withdrew { $amount } cr. Fee: { $fee } cr.
bank-transfer-self = You cannot transfer crowns to your own account.
bank-transfer-own = Transfers between accounts of the same owner are not allowed.
bank-transfer-unavailable = The recipient's account cannot accept this transfer.
bank-transfer-success = Sent { $amount } cr. to account { $account }. Fee: { $fee } cr.
bank-transfer-received = Received { $amount } cr. from account { $account }.

bank-advance = You have received an advance of { $amount } cr. It can't be withdrawn or transferred, and the corporation will withhold it from your salary at the end of the shift.
bank-money-given = Central Command has credited { $amount } cr. to your account.

cmd-givemoney-desc = Credits crowns to the account of the character a player is currently playing.
cmd-givemoney-help = Usage: givemoney <player> <amount>
cmd-givemoney-hint-amount = <amount>
cmd-givemoney-no-account = { $player } has no character with a bank account right now.
cmd-givemoney-success = Credited { $amount } cr. to account { $account } of { $player }. Balance: { $balance } cr.

bank-payslip-wrap = [font="Monospace" size=12]{ $message }[/font]
bank-payslip-title = PAYSLIP
bank-payslip-earned = { $share ->
    [100] Shift salary
   *[other] Salary for { $share }% of shift
}
bank-payslip-advance = Advance withheld
bank-payslip-oxygen = Oxygen
bank-payslip-bed = Bunk
bank-payslip-uniform = Uniform wear
bank-payslip-loyalty = Loyalty contribution
bank-payslip-total = Paid out
bank-payslip-balance = Balance
