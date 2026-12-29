SELECT
    COUNT(*)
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
