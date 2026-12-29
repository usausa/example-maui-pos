UPDATE
    Products
SET
    Code = /*@ Code */'',
    Barcode = /*@ Barcode */'',
    Name = /*@ Name */'',
    Kana = /*@ Kana */'',
    Brand = /*@ Brand */'',
    ModelNo = /*@ ModelNo */'',
    CategoryId = /*@ CategoryId */'',
    Kind = /*@ Kind */'',
    Price = /*@ Price */0,
    TaxIncluded = /*@ TaxIncluded */1,
    TaxRateId = /*@ TaxRateId */'',
    Cost = /*@ Cost */0,
    PointRate = /*@ PointRate */0,
    RequiresSerial = /*@ RequiresSerial */1,
    TrackInventory = /*@ TrackInventory */1,
    AllowsPriceOverride = /*@ AllowsPriceOverride */1,
    Unit = /*@ Unit */'',
    IsActive = /*@ IsActive */1,
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = /*@ Id */''
    AND Version = /*@ Version */0
    AND IsDeleted = 0
RETURNING
    *
