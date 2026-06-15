using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Trabajo_Final.Data;
using Trabajo_Final.Models;

namespace Trabajo_Final.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransactionsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TransactionsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public IActionResult Get()
    {
        
        var transactions = _context.Transactions.OrderByDescending(t => t.DateTime).ToList();
        return Ok(transactions);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Transaction transaction)
    {
      
        if (transaction.CryptoAmount <= 0)
            return BadRequest("La cantidad debe ser mayor a 0.");

        if (string.IsNullOrEmpty(transaction.Action) || string.IsNullOrEmpty(transaction.CryptoCode))
            return BadRequest("La acción y el código de la cripto son obligatorios.");

        
        transaction.Action = transaction.Action.ToLower();
        transaction.CryptoCode = transaction.CryptoCode.ToLower();

        
        if (transaction.Action == "sale")
        {
            var compras = _context.Transactions
                .Where(t => t.CryptoCode == transaction.CryptoCode && t.Action == "purchase")
                .Sum(t => t.CryptoAmount);

            var ventas = _context.Transactions
                .Where(t => t.CryptoCode == transaction.CryptoCode && t.Action == "sale")
                .Sum(t => t.CryptoAmount);

            var saldo = compras - ventas;

            if (transaction.CryptoAmount > saldo)
                return BadRequest($"Saldo insuficiente. Tenés {saldo} {transaction.CryptoCode.ToUpper()} disponibles.");
        }

    
        decimal precioCripto = 0;
        using (var httpClient = new HttpClient())
        {
            try
            {
                var url = $"https://criptoya.com/api/satoshitango/{transaction.CryptoCode}/ars";
                var response = await httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                    return BadRequest("No se pudo obtener el precio en CriptoYa. Verificá el código de la moneda.");

                var jsonResponse = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonResponse);

                
                if (transaction.Action == "purchase")
                    precioCripto = doc.RootElement.GetProperty("ask").GetDecimal();
                else
                    precioCripto = doc.RootElement.GetProperty("bid").GetDecimal();
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error al conectar con CriptoYa: {ex.Message}");
            }
        }

        
        transaction.Money = transaction.CryptoAmount * precioCripto;

        if (transaction.DateTime == default)
            transaction.DateTime = DateTime.Now;

        
        _context.Transactions.Add(transaction);
        await _context.SaveChangesAsync();

        return Ok(transaction);
    }
    [HttpGet("{id}")]
    public IActionResult GetById(int id)
    {
        var transaction = _context.Transactions.Find(id);
        if (transaction == null) return NotFound("Transacción no encontrada.");
        return Ok(transaction);
    }

    [HttpPatch("{id}")]
    public async Task<IActionResult> UpdateMoney(int id, [FromBody] Transaction updateData)
    {
        var transaction = await _context.Transactions.FindAsync(id);
        if (transaction == null) return NotFound();

        transaction.Money = updateData.Money;
        await _context.SaveChangesAsync();
        return Ok(transaction);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var transaction = await _context.Transactions.FindAsync(id);
        if (transaction == null) return NotFound();

        _context.Transactions.Remove(transaction);
        await _context.SaveChangesAsync();
        return Ok("Transacción eliminada.");
    }
    [HttpGet("portfolio")]
    public async Task<IActionResult> GetPortfolio()
    {
        var transactions = _context.Transactions.ToList();
        var cryptos = transactions.Select(t => t.CryptoCode).Distinct();

        var detalle = new List<object>();
        decimal totalGeneral = 0;

        using (var httpClient = new HttpClient())
        {
            foreach (var crypto in cryptos)
            {
                var compras = transactions.Where(t => t.CryptoCode == crypto && t.Action == "purchase").Sum(t => t.CryptoAmount);
                var ventas = transactions.Where(t => t.CryptoCode == crypto && t.Action == "sale").Sum(t => t.CryptoAmount);
                var saldo = compras - ventas;

                if (saldo > 0) 
                {
                    decimal precioActual = 0;
                    try
                    {
                        
                        var response = await httpClient.GetAsync($"https://criptoya.com/api/satoshitango/{crypto}/ars");
                        if (response.IsSuccessStatusCode)
                        {
                            var jsonResponse = await response.Content.ReadAsStringAsync();
                            using var doc = JsonDocument.Parse(jsonResponse);
                            precioActual = doc.RootElement.GetProperty("bid").GetDecimal();
                        }
                    }
                    catch {  }

                    decimal dinero = saldo * precioActual;
                    totalGeneral += dinero;

                    detalle.Add(new
                    {
                        Criptomoneda = crypto.ToUpper(),
                        Cantidad = saldo,
                        Dinero = dinero
                    });
                }
            }
        }

        return Ok(new { detalle = detalle, total = totalGeneral });
    }
}