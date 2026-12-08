using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_Restaurante.Data;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Proyecto_Restaurante.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Estadísticas de Mesas (Libre, Reservada, Ocupada)
            var mesas = await _context.Mesas.ToListAsync();
            ViewBag.TotalMesas = mesas.Count;
            ViewBag.MesasOcupadas = mesas.Count(m => m.Estado != null && m.Estado.Trim().ToLower() == "ocupada");
            ViewBag.MesasReservadas = mesas.Count(m => m.Estado != null && m.Estado.Trim().ToLower() == "reservada");
            ViewBag.MesasDisponibles = mesas.Count(m => m.Estado != null && m.Estado.Trim().ToLower() == "libre");
            ViewBag.MesasLibres = ViewBag.MesasDisponibles;

            // 2. Pedidos pendientes activos y ventas pagadas de hoy
            var hoy = DateTime.Today;
            var pedidosHoyList = await _context.Pedidos
                .Where(p => p.FechaHora >= hoy)
                .ToListAsync();

            ViewBag.PedidosPendientes = await _context.Pedidos
                .CountAsync(p => p.Estado != null && p.Estado.Trim().ToLower() == "pendiente");

            ViewBag.TotalVentasHoy = pedidosHoyList
                .Where(p => p.Estado != null && p.Estado.Trim().ToLower() == "pagado")
                .Sum(p => p.Total);

            // 3. Productos activos en catálogo
            ViewBag.TotalProductos = await _context.Productos.CountAsync(p => p.Disponible);

            // 4. Últimos pedidos para la tabla del Dashboard (incluyendo la Mesa)
            var ultimosPedidos = await _context.Pedidos
                .Include(p => p.Mesa)
                .OrderByDescending(p => p.FechaHora)
                .Take(5)
                .ToListAsync();

            return View(ultimosPedidos);
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> ReporteVentas(DateTime? fechaInicio, DateTime? fechaFin)
        {
            var inicio = fechaInicio ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fin = fechaFin ?? DateTime.Today;

            var inicioAjustado = inicio.Date;
            var finAjustado = fin.Date.AddDays(1).AddTicks(-1);

            // Todos los pedidos pagados (para métricas por defecto: hoy y total general)
            var todosPagados = await _context.Pedidos
                .Where(p => p.Estado != null && p.Estado.Trim().ToLower() == "pagado")
                .ToListAsync();

            var hoy = DateTime.Today;
            var manana = hoy.AddDays(1);

            var ventasHoyMonto = todosPagados
                .Where(p => p.FechaHora >= hoy && p.FechaHora < manana)
                .Sum(p => p.Total);

            var ventasHoyCantidad = todosPagados
                .Count(p => p.FechaHora >= hoy && p.FechaHora < manana);

            var ventasTotalHistoricoMonto = todosPagados.Sum(p => p.Total);
            var ventasTotalHistoricoCantidad = todosPagados.Count;

            // Pedidos pagados dentro del rango seleccionado con su detalle de productos
            var pedidosFiltrados = await _context.Pedidos
                .Include(p => p.Mesa)
                .Include(p => p.Detalles)
                    .ThenInclude(d => d.Producto)
                .Where(p => p.FechaHora >= inicioAjustado && p.FechaHora <= finAjustado)
                .Where(p => p.Estado != null && p.Estado.Trim().ToLower() == "pagado")
                .OrderByDescending(p => p.FechaHora)
                .ToListAsync();

            ViewBag.FechaInicio = inicioAjustado.ToString("yyyy-MM-dd");
            ViewBag.FechaFin = fin.Date.ToString("yyyy-MM-dd");

            ViewBag.VentasHoyMonto = ventasHoyMonto;
            ViewBag.VentasHoyCantidad = ventasHoyCantidad;
            ViewBag.VentasTotalMonto = ventasTotalHistoricoMonto;
            ViewBag.VentasTotalCantidad = ventasTotalHistoricoCantidad;

            ViewBag.TotalVentas = pedidosFiltrados.Sum(p => p.Total);
            ViewBag.CantidadPedidos = pedidosFiltrados.Count;

            return View(pedidosFiltrados);
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}