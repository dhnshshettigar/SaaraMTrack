# Payment Reference Number Implementation Guide

## Overview
Add dynamic payment reference field that changes based on payment mode selection.

## Step 1: Run SQL Migration

Run the script: `SaaraMTrack/Database/AddPaymentReferenceNumber.sql`

This adds:
- `PaymentReferenceNumber NVARCHAR(100) NULL`
- Index for faster searching

## Step 2: Update Transaction Model

? ALREADY DONE - PaymentReferenceNumber property added to `Transaction.cs`

## Step 3: Update TransactionController.cs

### A. Update Edit GET method (line ~655)

Find this code:
```csharp
model.PaymentType = dr["PaymentType"]?.ToString();
model.PaymentMode = dr["PaymentMode"]?.ToString();
model.Remarks = dr["Remarks"]?.ToString();
```

Change to:
```csharp
model.PaymentType = dr["PaymentType"]?.ToString();
model.PaymentMode = dr["PaymentMode"]?.ToString();
model.PaymentReferenceNumber = dr["PaymentReferenceNumber"]?.ToString();
model.Remarks = dr["Remarks"]?.ToString();
```

### B. Update Edit POST method (line ~750)

Find the UPDATE query and add PaymentReferenceNumber:
```csharp
string query = @"
    UPDATE Transactions SET
        LeadId=@LeadId,
        ProductId=@ProductId,
        InvoiceNumber=@InvoiceNumber,
        TransactionDate=@TransactionDate,
        ProductPrice=@ProductPrice,
        TaxAmount=@TaxAmount,
        CgstAmount=@CgstAmount,
        SgstAmount=@SgstAmount,
        IgstAmount=@IgstAmount,
        GstRate=@GstRate,
        SacCode=@SacCode,
        DocumentType=@DocumentType,
        DocumentNumber=@DocumentNumber,
        TotalPayable=@TotalPayable,
        ProductSerialNumber=@ProductSerialNumber,
        AdvancePaid=@AdvancePaid,
        DiscountPercent=@DiscountPercent,
        PaymentType=@PaymentType,
        PaymentMode=@PaymentMode,
        PaymentReferenceNumber=@PaymentReferenceNumber,
        Remarks=@Remarks
    WHERE TransactionId=@TransactionId";
```

Then add the parameter:
```csharp
cmd.Parameters.AddWithValue("@PaymentReferenceNumber", model.PaymentReferenceNumber ?? "");
```

### C. Update GetReceiptData method (line ~1000)

Find this code:
```csharp
PaymentType = dr["PaymentType"]?.ToString(),
PaymentMode = dr["PaymentMode"]?.ToString(),
Remarks = dr["Remarks"]?.ToString()
```

Change to:
```csharp
PaymentType = dr["PaymentType"]?.ToString(),
PaymentMode = dr["PaymentMode"]?.ToString(),
PaymentReferenceNumber = dr["PaymentReferenceNumber"]?.ToString(),
Remarks = dr["Remarks"]?.ToString()
```

## Step 4: Update Create.cshtml View

Add this field AFTER Payment Mode and BEFORE Payment Amount:

```html
<div class="col-md-6 form-group floating-field" id="paymentReferenceField" style="display:none;">
    @Html.TextBoxFor(m => m.PaymentReferenceNumber,
        new { @class = "form-control", placeholder = " ", id = "PaymentReferenceNumber" })
    <label id="paymentReferenceLabel">Payment Reference</label>
</div>
```

Add this JavaScript at the bottom (before closing `</div>`):

```javascript
<script>
(function () {
    var paymentModeSelect = document.getElementById('PaymentMode');
    var referenceField = document.getElementById('paymentReferenceField');
    var referenceInput = document.getElementById('PaymentReferenceNumber');
    var referenceLabel = document.getElementById('paymentReferenceLabel');

    if (!paymentModeSelect || !referenceField) return;

    function updateReferenceField() {
        var mode = paymentModeSelect.value;
        
        if (mode === 'Cash' || mode === '') {
            referenceField.style.display = 'none';
            referenceInput.removeAttribute('required');
            referenceInput.value = '';
        } else {
            referenceField.style.display = 'block';
            referenceInput.setAttribute('required', 'required');
            
            // Update label and placeholder based on payment mode
            switch(mode) {
                case 'Cheque':
                    referenceLabel.textContent = 'Cheque Number';
                    referenceInput.placeholder = 'Enter cheque number';
                    break;
                case 'UPI':
                    referenceLabel.textContent = 'UPI Transaction ID';
                    referenceInput.placeholder = 'Enter UPI transaction ID';
                    break;
                case 'Bank':
                    referenceLabel.textContent = 'Bank Reference Number';
                    referenceInput.placeholder = 'Enter bank reference number';
                    break;
                default:
                    referenceLabel.textContent = 'Payment Reference';
                    referenceInput.placeholder = 'Enter payment reference';
            }
        }
    }

    paymentModeSelect.addEventListener('change', updateReferenceField);
    updateReferenceField(); // Initialize on page load
})();
</script>
```

## Step 5: Update Edit.cshtml View

Add the same field and JavaScript as in Create.cshtml

## Step 6: Update Index.cshtml View (Optional)

Add column to show payment reference in transaction list:

Add header:
```html
<th>Payment Mode</th>
<th>Payment Reference</th>
```

Add data cell:
```html
<td>@t.PaymentMode</td>
<td>@t.PaymentReferenceNumber</td>
```

## How It Works

### User Experience:

1. **Select Payment Mode** ? Field appears/hides automatically
2. **Cash** ? No reference field (hidden)
3. **Cheque** ? "Cheque Number" label appears
4. **UPI** ? "UPI Transaction ID" label appears
5. **Bank** ? "Bank Reference Number" label appears

### Dynamic Labels:
- Label text changes based on selection
- Placeholder text provides additional guidance
- Field is required when visible
- Field is hidden and not required for Cash payments

### Example:
```
Payment Mode: Cheque
[Cheque Number field appears]
Label: "Cheque Number"
Placeholder: "Enter cheque number"
Required: Yes

Payment Mode: UPI
[Field changes]
Label: "UPI Transaction ID"
Placeholder: "Enter UPI transaction ID"
Required: Yes

Payment Mode: Cash
[Field disappears]
Required: No
```

## Benefits

? **User-Friendly**: Clear labels based on context
? **No Confusion**: Users know exactly what to enter
? **Flexible**: One field handles all payment modes
? **Validation**: Required only when needed
? **Searchable**: Single column to index and search
? **Maintainable**: Easy to add new payment modes

## Testing Checklist

- [ ] Run SQL migration
- [ ] Update TransactionController (3 locations)
- [ ] Update Create.cshtml (field + JavaScript)
- [ ] Update Edit.cshtml (field + JavaScript)
- [ ] Update Index.cshtml (optional display)
- [ ] Test Cash payment (field hidden)
- [ ] Test Cheque payment (shows "Cheque Number")
- [ ] Test UPI payment (shows "UPI Transaction ID")
- [ ] Test Bank payment (shows "Bank Reference Number")
- [ ] Test Edit existing transaction
- [ ] Test receipt PDF generation

## Sample Data

**Cheque Payment:**
```
Payment Mode: Cheque
Payment Reference: CHQ-123456
```

**UPI Payment:**
```
Payment Mode: UPI
Payment Reference: 234567890123
```

**Bank Transfer:**
```
Payment Mode: Bank
Payment Reference: NEFT/12345/ABC
```

**Cash Payment:**
```
Payment Mode: Cash
Payment Reference: (empty - field not shown)
```

This implementation provides a clean, professional solution for capturing payment details!
