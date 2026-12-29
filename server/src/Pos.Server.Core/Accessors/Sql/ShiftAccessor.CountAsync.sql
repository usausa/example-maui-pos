SELECT
    COUNT(*)
FROM
    Shifts
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(terminalId)) { */
    AND TerminalId = /*@ terminalId */''
/*% } */
/*% if (IsNotNull(status)) { */
    AND Status = /*@ status */''
/*% } */
/*% if (IsNotNull(from)) { */
    AND BusinessDate >= /*@ from */''
/*% } */
/*% if (IsNotNull(to)) { */
    AND BusinessDate <= /*@ to */''
/*% } */
