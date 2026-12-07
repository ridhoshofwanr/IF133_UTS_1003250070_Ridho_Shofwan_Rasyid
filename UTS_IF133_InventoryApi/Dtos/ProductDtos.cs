using System.ComponentModel.DataAnnotations;
using UTS_IF133_InventoryApi.Models;

namespace UTS_IF133_InventoryApi.Dtos;

// Soal 3a: kontrak input untuk POST. Id tidak ada di sini karena dibuat oleh database.
public record CreateProductDto
{
    [Required(ErrorMessage = "Code wajib diisi.")]
    [StringLength(20, ErrorMessage = "Code maksimal 20 karakter.")]
    public string Code { get; init; } = string.Empty;

    [Required(ErrorMessage = "Name wajib diisi.")]
    [StringLength(100, ErrorMessage = "Name maksimal 100 karakter.")]
    public string Name { get; init; } = string.Empty;

    // MinimumIsExclusive = true -> harus > 0 (bukan >= 0).
    // ParseLimitsInInvariantCulture penting: di locale Indonesia "0.01" bisa terbaca salah.
    [Range(typeof(decimal), "0", "79228162514264337593543950335",
        MinimumIsExclusive = true,
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true,
        ErrorMessage = "Price harus lebih besar dari 0.")]
    public decimal Price { get; init; }

    [Range(0, int.MaxValue, ErrorMessage = "Stock tidak boleh negatif.")]
    public int Stock { get; init; }

    public bool IsActive { get; init; } = true;
}

// PUT mengganti seluruh data, jadi aturannya sama dengan create.
public record UpdateProductDto : CreateProductDto;

// Kontrak output: yang dikirim balik ke client.
public record ProductResponseDto(int Id, string Code, string Name, decimal Price, int Stock, bool IsActive)
{
    public static ProductResponseDto From(Product p) => new(p.Id, p.Code, p.Name, p.Price, p.Stock, p.IsActive);
}
