SELECT
    COUNT(*)
FROM
    Orders
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(status)) { */
    AND Status = /*@ status */''
/*% } */
/*% if (openOnly) { */
    AND Status IN ('Ordered', 'Arrived')
/*% } */
/*% if (IsNotNull(type)) { */
    AND Type = /*@ type */''
/*% } */
/*% if (IsNotNull(customerId)) { */
    AND CustomerId = /*@ customerId */''
/*% } */
/*% if (IsNotNull(keyword)) { */
    AND (
        OrderNo LIKE /*@ keyword */'' ESCAPE '\'
        OR CustomerName LIKE /*@ keyword */'' ESCAPE '\'
        OR Phone LIKE /*@ keyword */'' ESCAPE '\'
    )
/*% } */
/*% if (IsNotNull(orderedFrom)) { */
    AND OrderedAt >= /*@ orderedFrom */''
/*% } */
/*% if (IsNotNull(orderedTo)) { */
    AND OrderedAt < /*@ orderedTo */''
/*% } */
