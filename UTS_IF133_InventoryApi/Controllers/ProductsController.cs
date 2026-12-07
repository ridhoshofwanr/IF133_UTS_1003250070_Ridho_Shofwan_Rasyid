using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UTS_IF133_InventoryApi.Data;
using UTS_IF133_InventoryApi.Dtos;
using UTS_IF133_InventoryApi.Models;

namespace UTS_IF133_InventoryApi.Controllers;

[ApiController]                 // validasi DTO otomatis -> 400 ValidationProblemDetails
[Route("api/[controller]")]     // -> /api/products
[Produces("application/json")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    // GET /api/products -> 200
    [HttpGet]
    [ProducesResponseType<IEnumerable<ProductResponseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProductResponseDto>>> GetAll(CancellationToken ct)
    {
        var products = await db.Products.AsNoTracking()
            .OrderBy(p => p.Id)
            .Select(p => new ProductResponseDto(p.Id, p.Code, p.Name, p.Price, p.Stock, p.IsActive))
            .ToListAsync(ct);
        return Ok(products);
    }

    // GET /api/products/5 -> 200 / 404
    [HttpGet("{id:int}")]
    [ProducesResponseType<ProductResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductResponseDto>> GetById(int id, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null) return NotFoundProblem(id);
        return Ok(ProductResponseDto.From(product));
    }

    // POST /api/products -> 201 (+ header Location) / 400 / 409
    [HttpPost]
    [ProducesResponseType<ProductResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductResponseDto>> Create(CreateProductDto dto, CancellationToken ct)
    {
        var code = dto.Code.Trim();
        if (await db.Products.AnyAsync(p => p.Code == code, ct)) return DuplicateCodeProblem(code);

        var product = new Product
        {
            Code = code,
            Name = dto.Name.Trim(),
            Price = dto.Price,
            Stock = dto.Stock,
            IsActive = dto.IsActive
        };
        db.Products.Add(product);
        if (!await TrySaveAsync(ct)) return DuplicateCodeProblem(code);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, ProductResponseDto.From(product));
    }

    // PUT /api/products/5 -> 204 / 400 / 404 / 409
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, UpdateProductDto dto, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct);
        if (product is null) return NotFoundProblem(id);

        var code = dto.Code.Trim();
        if (await db.Products.AnyAsync(p => p.Code == code && p.Id != id, ct)) return DuplicateCodeProblem(code);

        product.Code = code;
        product.Name = dto.Name.Trim();
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.IsActive = dto.IsActive;
        if (!await TrySaveAsync(ct)) return DuplicateCodeProblem(code);

        return NoContent();
    }

    // DELETE /api/products/5 -> 204 / 404
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct);
        if (product is null) return NotFoundProblem(id);

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    // Jaga-jaga kalau dua request dengan Code sama masuk bersamaan dan lolos cek AnyAsync:
    // unique index di database tetap menolak, dan kita ubah jadi 409 (bukan 500).
    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            return false;
        }
    }

    private ObjectResult NotFoundProblem(int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "Produk tidak ditemukan",
            detail: $"Produk dengan id {id} tidak ditemukan.");

    private ObjectResult DuplicateCodeProblem(string code) =>
        Problem(statusCode: StatusCodes.Status409Conflict, title: "Code produk sudah dipakai",
            detail: $"Produk dengan code '{code}' sudah ada.");
}
