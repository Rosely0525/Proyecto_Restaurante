using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Proyecto_Restaurante.Data;
using Proyecto_Restaurante.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Proyecto_Restaurante.Controllers
{
    [Authorize]
    public class PedidoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PedidoController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Pedido (Lista operativa: solo Pendiente y Entregado)
        public async Task<IActionResult> Index()
        {
            var pedidosActivos = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .Where(p => p.Estado != null && p.Estado.Trim().ToLower() != "pagado")
                .OrderByDescending(p => p.FechaHora)
                .ToListAsync();

            return View(pedidosActivos);
        }

        // GET: Pedido/Cocina (Solo pedidos Pendiente de preparación)
        public async Task<IActionResult> Cocina()
        {
            var pedidosCocina = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .Where(p => p.Estado != null && p.Estado.Trim().ToLower() == "pendiente")
                .OrderBy(p => p.FechaHora)
                .ToListAsync();

            return View(pedidosCocina);
        }

        // GET: Pedido/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var pedido = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (pedido == null) return NotFound();

            return View(pedido);
        }

        // GET: Pedido/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await CargarListasCreateAsync();
            return View(new Pedido { Estado = "Pendiente" });
        }

        // POST: Pedido/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int MesaId, int[] productoIds, int[] cantidades)
        {
            if (MesaId <= 0)
            {
                ModelState.AddModelError("MesaId", "Debe seleccionar una mesa.");
            }

            if (productoIds == null || cantidades == null || productoIds.Length == 0)
            {
                ModelState.AddModelError(string.Empty, "Debe agregar al menos un producto al pedido.");
            }

            if (!ModelState.IsValid)
            {
                await CargarListasCreateAsync(MesaId);
                return View(new Pedido { MesaId = MesaId, Estado = "Pendiente" });
            }

            var pedido = new Pedido
            {
                MesaId = MesaId,
                FechaHora = DateTime.Now,
                Estado = "Pendiente",
                Detalles = new List<DetallePedido>()
            };

            decimal totalPedido = 0;

            for (int i = 0; i < productoIds.Length; i++)
            {
                if (i >= cantidades.Length || cantidades[i] <= 0) continue;

                var producto = await _context.Productos.FindAsync(productoIds[i]);
                if (producto == null) continue;

                var subtotal = producto.Precio * cantidades[i];
                totalPedido += subtotal;

                pedido.Detalles.Add(new DetallePedido
                {
                    ProductoId = producto.Id,
                    Cantidad = cantidades[i],
                    PrecioUnitario = producto.Precio
                });
            }

            if (!pedido.Detalles.Any())
            {
                ModelState.AddModelError(string.Empty, "No se encontraron productos válidos para registrar el pedido.");
                await CargarListasCreateAsync(MesaId);
                return View(pedido);
            }

            pedido.Total = totalPedido;
            _context.Pedidos.Add(pedido);

            // Si la mesa estaba Libre, pasa a Ocupada; si estaba Reservada, se mantiene
            var mesa = await _context.Mesas.FindAsync(MesaId);
            if (mesa != null &&
                string.Equals(mesa.Estado?.Trim(), "Libre", StringComparison.OrdinalIgnoreCase))
            {
                mesa.Estado = "Ocupada";
                _context.Update(mesa);
            }

            await _context.SaveChangesAsync();
            TempData["MensajeExito"] = $"Pedido #{pedido.Id} registrado en estado Pendiente.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Pedido/CambiarEstado (Pendiente -> Entregado -> Pagado)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, string nuevoEstado, string? origen)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Mesa)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null) return NotFound();

            var estadoNormalizado = (nuevoEstado ?? string.Empty).Trim().ToLower();

            if (estadoNormalizado == "entregado")
            {
                pedido.Estado = "Entregado";
            }
            else if (estadoNormalizado == "pagado")
            {
                pedido.Estado = "Pagado";

                // Al pagar el pedido, liberar la mesa automáticamente
                if (pedido.Mesa != null)
                {
                    pedido.Mesa.Estado = "Libre";
                    _context.Update(pedido.Mesa);
                }
            }
            else if (estadoNormalizado == "pendiente")
            {
                pedido.Estado = "Pendiente";
            }

            _context.Update(pedido);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(origen) && origen.Trim().ToLower() == "cocina")
            {
                return RedirectToAction(nameof(Cocina));
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Pedido/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var pedido = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null) return NotFound();

            ViewBag.Mesas = new SelectList(await _context.Mesas.OrderBy(m => m.Numero).ToListAsync(), "Id", "Numero", pedido.MesaId);
            return View(pedido);
        }

        // POST: Pedido/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string Estado)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Mesa)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null) return NotFound();

            var estadoNormalizado = (Estado ?? string.Empty).Trim().ToLower();

            if (estadoNormalizado == "pagado")
            {
                pedido.Estado = "Pagado";
                if (pedido.Mesa != null)
                {
                    pedido.Mesa.Estado = "Libre";
                    _context.Update(pedido.Mesa);
                }
            }
            else if (estadoNormalizado == "entregado")
            {
                pedido.Estado = "Entregado";
                if (pedido.Mesa != null)
                {
                    pedido.Mesa.Estado = "Ocupada";
                    _context.Update(pedido.Mesa);
                }
            }
            else
            {
                pedido.Estado = "Pendiente";
                if (pedido.Mesa != null)
                {
                    pedido.Mesa.Estado = "Ocupada";
                    _context.Update(pedido.Mesa);
                }
            }

            _context.Update(pedido);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: Pedido/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var pedido = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (pedido == null) return NotFound();

            return View(pedido);
        }

        // POST: Pedido/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido != null)
            {
                // Si se cancela/elimina un pedido que aún no estaba pagado, liberar su mesa
                if (pedido.Mesa != null && (pedido.Estado == null || pedido.Estado.Trim().ToLower() != "pagado"))
                {
                    pedido.Mesa.Estado = "Libre";
                    _context.Update(pedido.Mesa);
                }

                _context.Pedidos.Remove(pedido);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task CargarListasCreateAsync(int? mesaSeleccionada = null)
        {
            var mesas = await _context.Mesas
                .Where(m => m.Estado != null &&
                           (m.Estado.Trim().ToLower() == "ocupada" || m.Estado.Trim().ToLower() == "reservada"))
                .OrderBy(m => m.Numero)
                .Select(m => new
                {
                    m.Id,
                    Texto = $"Mesa {m.Numero} ({m.Estado})"
                })
                .ToListAsync();

            ViewBag.MesaId = new SelectList(mesas, "Id", "Texto", mesaSeleccionada);
            ViewBag.Mesas = ViewBag.MesaId;
            ViewBag.Productos = await _context.Productos
                .Where(p => p.Disponible)
                .OrderBy(p => p.Nombre)
                .ToListAsync();
        }
    }
}