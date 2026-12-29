SELECT
    COUNT(*)
FROM
    Transactions
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(terminalId)) { */
    AND TerminalId = /*@ terminalId */''
/*% } */
/*% if (IsNotNull(staffId)) { */
    AND StaffId = /*@ staffId */''
/*% } */
/*% if (IsNotNull(shiftId)) { */
    AND ShiftId = /*@ shiftId */''
/*% } */
/*% if (IsNotNull(customerId)) { */
    AND CustomerId = /*@ customerId */''
/*% } */
/*% if (IsNotNull(from)) { */
    AND BusinessDate >= /*@ from */''
/*% } */
/*% if (IsNotNull(to)) { */
    AND BusinessDate <= /*@ to */''
/*% } */
/*% if (IsNotNull(type)) { */
    AND Type = /*@ type */''
/*% } */
/*% if (IsNotNull(status)) { */
    AND Status = /*@ status */''
/*% } */
/*% if (IsNotNull(serialNumber)) { */
    AND Id IN (
        SELECT
            l.TransactionId
        FROM
            TransactionLines l
        JOIN TransactionLineSerials s ON
            s.TransactionLineId = l.Id
        WHERE
            s.SerialNumber = /*@ serialNumber */''
    )
/*% } */
