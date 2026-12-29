SELECT
    *
FROM
    InventoryChanges
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(productId)) { */
    AND ProductId = /*@ productId */''
/*% } */
/*% if (IsNotNull(type)) { */
    AND Type = /*@ type */''
/*% } */
/*% if (IsNotNull(from)) { */
    AND OccurredAt >= /*@ from */''
/*% } */
/*% if (IsNotNull(to)) { */
    AND OccurredAt < /*@ to */''
/*% } */
ORDER BY
    OccurredAt DESC,
    Id DESC
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
