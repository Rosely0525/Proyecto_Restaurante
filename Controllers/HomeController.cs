using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_Restaurante.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Proyecto_Restaurante.Controllers
{
    [Authorize] // Exige estar autenticado para ver el Dashboard
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. Estadísticas de Mesas
            ViewBag.TotalMesas = await _context.Mesas.CountAsync();
            ViewBag.MesasOcupadas = await _context.Mesas.CountAsync(m => m.Estado == "Ocupada");
            ViewBag.MesasDisponibles = await _context.Mesas.CountAsync(m => m.Estado == "Disponible");

            // 2. Estadísticas de Pedidos del Día
            var hoy = System.DateTime.Today;

            var pedidosHoyList = await _context.Pedidos
                .Where(p => p.FechaHora >= hoy)
                .ToListAsync();

            ViewBag.PedidosPendientes = pedidosHoyList.Count(p => p.Estado == "Pendiente" || p.Estado == "En Preparacion" || p.Estado == "En Preparación");
            ViewBag.PedidosPreparados = pedidosHoyList.Count(p => p.Estado == "Preparado" || p.Estado == "Listo");

            // Tu cálculo seguro de ventas para SQLite
            ViewBag.TotalVentasHoy = pedidosHoyList.Sum(p => p.Total);

            // 3. Productos activos en catálogo
            ViewBag.TotalProductos = await _context.Productos.CountAsync(p => p.Disponible);

            // 4. Obtener los últimos pedidos para la tabla del Dashboard (incluyendo la Mesa)
            var ultimosPedidos = await _context.Pedidos
                .Include(p => p.Mesa)
                .OrderByDescending(p => p.FechaHora)
                .Take(5)
                .ToListAsync();

            // Pasamos 'ultimosPedidos' como modelo a la vista
            return View(ultimosPedidos);
        }

        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> ReporteVentas(DateTime? fechaInicio, DateTime? fechaFin)
        {
            // Por defecto, si no selecciona fechas, mostramos las ventas del mes actual
            var inicio = fechaInicio ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var fin = fechaFin ?? DateTime.Today;

            // Ajustamos 'fin' para incluir todo el día hasta las 23:59:59
            var finAjustado = fin.Date.AddDays(1).AddTicks(-1);

            // Consultar pedidos dentro del rango
            var pedidos = await _context.Pedidos
                .Include(p => p.Mesa)
                .Where(p => p.FechaHora >= inicio && p.FechaHora <= finAjustado)
                .OrderByDescending(p => p.FechaHora)
                .ToListAsync(); // Traemos a memoria para SQLite

            // Métricas del reporte
            ViewBag.FechaInicio = inicio.ToString("yyyy-MM-dd");
            ViewBag.FechaFin = fin.ToString("yyyy-MM-dd");
            ViewBag.TotalVentas = pedidos.Sum(p => p.Total);
            ViewBag.CantidadPedidos = pedidos.Count;

            return View(pedidos);
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}