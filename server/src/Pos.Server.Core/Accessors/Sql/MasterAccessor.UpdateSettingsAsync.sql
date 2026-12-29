UPDATE
    Settings
SET
    CompanyName = /*@ CompanyName */'',
    Currency = /*@ Currency */'',
    TaxRounding = /*@ TaxRounding */'',
    PointBasis = /*@ PointBasis */'',
    BusinessDayStartTime = /*@ BusinessDayStartTime */'',
    UpdatedAt = /*@ UpdatedAt */'',
    Version = Version + 1
WHERE
    Id = 1
    AND Version = /*@ Version */0
RETURNING
    *
