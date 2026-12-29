SELECT
    *
FROM
    Transactions
WHERE
    1 = 1
/*% if (IsNotNull(shiftId)) { */
    AND ShiftId = /*@ shiftId */''
/*% } */
/*% if (IsNotNull(businessDate)) { */
    AND BusinessDate = /*@ businessDate */''
/*% } */
/*% if (IsNotNull(type)) { */
    AND Type = /*@ type */''
/*% } */
ORDER BY
    TransactedAt DESC
LIMIT
    /*@ limit */100
