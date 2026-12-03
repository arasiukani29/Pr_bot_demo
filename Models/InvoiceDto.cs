using System.ComponentModel.DataAnnotations;

namespace DummyLoginApi.Models;

public class InvoiceLineItemDto
{
    [Required(ErrorMessage = "Description is required.", AllowEmptyStrings = false)]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Description must be between 1 and 200 characters.")]
    public string Description { get; set; } = string.Empty;
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }

    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "UnitPrice must be greater than zero.")]
    public decimal UnitPrice { get; set; }
    [Range(0, 100, ErrorMessage = "Discount percent must be between 0 and 100.")]
    public int DiscountPercent { get; set; }
}

public class CreateInvoiceRequestDto
{
    public int CustomerId { get; set; }
    [Range(0, 100, ErrorMessage = "Tax rate must be between 0 and 100 percent.")]
    public decimal TaxRate { get; set; }
    public List<InvoiceLineItemDto> Items { get; set; } = new();
}

public class PaymentRequestDto
{
    [Range(typeof(decimal), "0.01", "79228162514264337593543950335", ErrorMessage = "Payment amount must be greater than zero.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "PaymentMethod is required.", AllowEmptyStrings = false)]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "PaymentMethod must be between 1 and 50 characters.")]
    public string PaymentMethod { get; set; } = "Card";
}

public class InvoiceResponseDto
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public decimal Subtotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; }
}
