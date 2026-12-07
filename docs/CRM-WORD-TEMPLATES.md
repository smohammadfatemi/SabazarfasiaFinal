# CRM Word document templates

## Company-scoped template slots

Templates are stored below `App_Data/CrmQuotationTemplates/{companyId}/`:

- `active-template.docx`: sales quotation (backward-compatible path).
- `manufacturing-order.docx`: manufacturing instruction form.
- `goods-release.docx`: goods release / dispatch form.

The CRM template page selects one slot at a time. Uploading or removing a template changes only that slot for the active company. The manufacturing and goods-release slots are currently managed separately; their generation actions and operational data capture must be connected to the quotation/order workflow before they are used as live operational forms.

## Word field compatibility

The DOCX renderer supports both the portal's `{{FieldName}}` tokens and legacy Word `DOCPROPERTY` fields stored as complex or simple fields. The original DOCX package is used as the rendering base so logos, headers, footers, table layout, borders, and formatting remain in place.

Legacy quotation line-item aliases currently mapped include:

- `DisplayIndex`, `DisplayIndexInt`
- `Serial`, `ProductNumber`
- `Name`, `NameDescription`
- `Count`, `CountInt`, `ProductUnitType`
- `BaseUnitPriceComma`, `BaseUnitPriceCommaInt`, `TotalUnitPriceComma`, `TotalValueCommaInt`
- `DiscountCommaInt`, `TotalDiscountInt`
- `FinalPriceWithDiscountInt`, `TotalTaxInt`, `TotalTollCommaInt`, `VatComma`
- `FinalPriceWithDiscountAndTaxInt`, `FinalValueComma`

The renderer expands a legacy item row for each quotation line and preserves its Word row styling. The numbered legacy technical-property slots used by the supplied forms map in their observed template order: `CrmProperty15`, `CrmProperty16`, `CrmProperty0`, `CrmProperty18`, `CrmProperty3`, `CrmProperty4`, `CrmProperty5`, `CrmProperty6`, `CrmProperty7`, `CrmProperty8`, `CrmProperty9`, `CrmProperty17`, `CrmProperty21`, `CrmProperty22`, `CrmProperty23`, `CrmProperty24`.

Header and total aliases are mapped where their source values exist in the quotation record. Company identity/contact properties and Persian amount-in-words still require explicit company profile data and a verified number-to-words implementation; the renderer deliberately does not fabricate those values.
