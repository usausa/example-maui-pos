SELECT
    *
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
ORDER BY
/*% if (desc) { */
    /*# sort */OpenedAt DESC,
    Id DESC
/*% } else { */
    /*# sort */OpenedAt,
    Id
/*% } */
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
