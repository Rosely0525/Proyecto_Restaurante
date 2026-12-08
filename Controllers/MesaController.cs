
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_Restaurante.Data;
using Proyecto_Restaurante.Models;

[Authorize(Roles = "Administrador, Mesero")]
public class MesaController : Controller
{
    private readonly ApplicationDbContext _context;

    public MesaController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: MESAS
    public async Task<IActionResult> Index()    
    {
        return View(await _context.Mesas.ToListAsync());
    }

    // GET: MESAS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var mesa = await _context.Mesas
            .FirstOrDefaultAsync(m => m.Id == id);
        if (mesa == null)
        {
            return NotFound();
        }

        return View(mesa);
    }

    // GET: MESAS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: MESAS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Mesa mesa)
    {
        bool numeroExiste = await _context.Mesas
            .AnyAsync(m => m.Numero == mesa.Numero);

        if (numeroExiste)
        {
            ModelState.AddModelError(nameof(Mesa.Numero), "Ya existe una mesa registrada con este número.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(mesa);
            await _context.SaveChangesAsync();
            TempData["MensajeExito"] = $"Mesa {mesa.Numero} creada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        return View(mesa);
    }

    // GET: MESAS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var mesa = await _context.Mesas.FindAsync(id);
        if (mesa == null)
        {
            return NotFound();
        }
        return View(mesa);
    }

    // POST: MESAS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Mesa mesa)
    {
        if (id != mesa.Id)
        {
            return NotFound();
        }

        bool numeroDuplicado = await _context.Mesas
            .AnyAsync(m => m.Numero == mesa.Numero && m.Id != mesa.Id);

        if (numeroDuplicado)
        {
            ModelState.AddModelError(nameof(Mesa.Numero), "Ya existe otra mesa con este número.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(mesa);
                await _context.SaveChangesAsync();
                TempData["MensajeExito"] = $"Mesa {mesa.Numero} actualizada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Mesas.Any(e => e.Id == mesa.Id))
                {
                    return NotFound();
                }
                throw;
            }
        }

        return View(mesa);
    }

    // GET: MESAS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var mesa = await _context.Mesas
            .FirstOrDefaultAsync(m => m.Id == id);
        if (mesa == null)
        {
            return NotFound();
        }

        return View(mesa);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var mesa = await _context.Mesas.FindAsync(id);
        if (mesa == null)
        {
            return NotFound();
        }

        bool tienePedidos = await _context.Pedidos.AnyAsync(p => p.MesaId == id);
        if (tienePedidos)
        {
            TempData["MensajeError"] = "No se puede eliminar esta mesa porque tiene historial de pedidos registrados.";
            return RedirectToAction(nameof(Index));
        }

        _context.Mesas.Remove(mesa);
        await _context.SaveChangesAsync();
        TempData["MensajeExito"] = $"Mesa {mesa.Numero} eliminada correctamente.";
        return RedirectToAction(nameof(Index));
    }
    private bool MesaExists(int id)
    {
        return _context.Mesas.Any(e => e.Id == id);
    }
}
