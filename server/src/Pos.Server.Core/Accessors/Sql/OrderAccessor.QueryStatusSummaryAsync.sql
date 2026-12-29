SELECT
    Status,
    COUNT(*) AS Count
FROM
    Orders
WHERE
    Status IN ('Ordered', 'Arrived')
/*% if (IsNotNull(storeId)) { */
    AND StoreId = /*@ storeId */''
/*% } */
GROUP BY
    Status
