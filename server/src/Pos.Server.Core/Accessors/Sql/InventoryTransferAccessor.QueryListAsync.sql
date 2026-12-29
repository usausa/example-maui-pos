SELECT
    *
FROM
    InventoryTransfers
WHERE
    1 = 1
/*% if (IsNotNull(storeId)) { */
    AND (FromStoreId = /*@ storeId */'' OR ToStoreId = /*@ storeId */'')
/*% } */
/*% if (IsNotNull(fromStoreId)) { */
    AND FromStoreId = /*@ fromStoreId */''
/*% } */
/*% if (IsNotNull(toStoreId)) { */
    AND ToStoreId = /*@ toStoreId */''
/*% } */
/*% if (IsNotNull(status)) { */
    AND Status = /*@ status */''
/*% } */
/*% if (openOnly) { */
    AND Status IN ('Requested', 'Shipped')
/*% } */
ORDER BY
/*% if (desc) { */
    /*# sort */CreatedAt DESC,
    TransferNo DESC
/*% } else { */
    /*# sort */CreatedAt,
    TransferNo
/*% } */
LIMIT
    /*@ limit */20
OFFSET
    /*@ offset */0
