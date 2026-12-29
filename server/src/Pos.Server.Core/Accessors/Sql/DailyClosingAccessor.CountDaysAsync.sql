SELECT
    COUNT(*)
FROM (
    SELECT
        StoreId,
        BusinessDate
    FROM
        Shifts
    WHERE
        1 = 1
/*% if (IsNotNull(storeId)) { */
        AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(from)) { */
        AND BusinessDate >= /*@ from */''
/*% } */
/*% if (IsNotNull(to)) { */
        AND BusinessDate <= /*@ to */''
/*% } */
    UNION
    SELECT
        StoreId,
        BusinessDate
    FROM
        Transactions
    WHERE
        1 = 1
/*% if (IsNotNull(storeId)) { */
        AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(from)) { */
        AND BusinessDate >= /*@ from */''
/*% } */
/*% if (IsNotNull(to)) { */
        AND BusinessDate <= /*@ to */''
/*% } */
    UNION
    SELECT
        StoreId,
        BusinessDate
    FROM
        DailyClosings
    WHERE
        1 = 1
/*% if (IsNotNull(storeId)) { */
        AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(from)) { */
        AND BusinessDate >= /*@ from */''
/*% } */
/*% if (IsNotNull(to)) { */
        AND BusinessDate <= /*@ to */''
/*% } */
    ) d
LEFT JOIN DailyClosings c ON
    c.StoreId = d.StoreId
    AND c.BusinessDate = d.BusinessDate
WHERE
    1 = 1
/*% if (IsNotNull(status)) { */
    AND (CASE WHEN c.Id IS NULL THEN 'Open' ELSE 'Closed' END) = /*@ status */''
/*% } */
