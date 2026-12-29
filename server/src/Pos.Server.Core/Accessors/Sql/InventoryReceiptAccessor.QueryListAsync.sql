SELECT
    *
FROM
    InventoryReceipts
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND StoreId = /*@ storeId */''
/*% } */
/*% if (IsNotNull(supplierId)) { */
    AND SupplierId = /*@ supplierId */''
/*% } */
/*% if (IsNotNull(status)) { */
    AND Status = /*@ status */''
/*% } */
/*% if (IsNotNull(from)) { */
    AND ExpectedDate >= /*@ from */''
/*% } */
/*% if (IsNotNull(to)) { */
    AND ExpectedDate <= /*@ to */''
/*% } */
ORDER BY
/*% if (desc) { */
    /*# sort */CreatedAt DESC,
    Id DESC
/*% } else { */
    /*# sort */CreatedAt,
    Id
/*% } */
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
