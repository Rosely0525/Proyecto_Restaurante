using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_Restaurante.Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Proyecto_Restaurante.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class UsuariosController : Controller
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsuariosController(UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET: Usuarios
        public async Task<IActionResult> Index()
        {
            var usuarios = await _userManager.Users.ToListAsync();
            var usuarioRolesViewModel = new List<UsuarioConRolesViewModel>();

            foreach (var user in usuarios)
            {
                var roles = await _userManager.GetRolesAsync(user);
                usuarioRolesViewModel.Add(new UsuarioConRolesViewModel
                {
                    Id = user.Id,
                    Email = user.Email,
                    Roles = roles.ToList()
                });
            }

            return View(usuarioRolesViewModel);
        }

        // GET: Usuarios/Create
        public async Task<IActionResult> Create()
        {
            var roles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
            var model = new CrearUsuarioViewModel
            {
                RolesDisponibles = roles
            };
            return View(model);
        }

        // POST: Usuarios/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CrearUsuarioViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new IdentityUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
                var resultado = await _userManager.CreateAsync(user, model.Password);

                if (resultado.Succeeded)
                {
                    if (!string.IsNullOrEmpty(model.RoleSeleccionado))
                    {
                        await _userManager.AddToRoleAsync(user, model.RoleSeleccionado);
                    }
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            model.RolesDisponibles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();
            return View(model);
        }

        // GET: Usuarios/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var rolesUsuario = await _userManager.GetRolesAsync(user);
            var todosRoles = await _roleManager.Roles.Select(r => r.Name).ToListAsync();

            var model = new EditarUsuarioRolesViewModel
            {
                UserId = user.Id,
                Email = user.Email,
                RoleSeleccionado = rolesUsuario.FirstOrDefault(),
                RolesDisponibles = todosRoles
            };

            return View(model);
        }

        // POST: Usuarios/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditarUsuarioRolesViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return NotFound();

            var rolesActuales = await _userManager.GetRolesAsync(user);

            var resultadoQuitar = await _userManager.RemoveFromRolesAsync(user, rolesActuales);
            if (!resultadoQuitar.Succeeded)
            {
                ModelState.AddModelError("", "No se pudieron quitar los roles anteriores.");
                return View(model);
            }

            if (!string.IsNullOrEmpty(model.RoleSeleccionado))
            {
                var resultadoAsignar = await _userManager.AddToRoleAsync(user, model.RoleSeleccionado);
                if (!resultadoAsignar.Succeeded)
                {
                    ModelState.AddModelError("", "No se pudo asignar el nuevo rol.");
                    return View(model);
                }
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Usuarios/CambiarPassword/5
        [HttpGet]
        public async Task<IActionResult> CambiarPassword(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            ViewBag.UsuarioId = user.Id;
            ViewBag.UsuarioEmail = user.Email;
            return View();
        }

        // POST: Usuarios/CambiarPassword/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarPassword(string id, string nuevaPassword, string confirmarPassword)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            ViewBag.UsuarioId = user.Id;
            ViewBag.UsuarioEmail = user.Email;

            if (string.IsNullOrWhiteSpace(nuevaPassword) || nuevaPassword.Length < 6)
            {
                ModelState.AddModelError(string.Empty, "La nueva contraseña debe tener al menos 6 caracteres.");
                return View();
            }

            if (nuevaPassword != confirmarPassword)
            {
                ModelState.AddModelError(string.Empty, "Las contraseñas no coinciden.");
                return View();
            }

            if (await _userManager.HasPasswordAsync(user))
            {
                var removeResult = await _userManager.RemovePasswordAsync(user);
                if (!removeResult.Succeeded)
                {
                    foreach (var error in removeResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    return View();
                }
            }

            var addResult = await _userManager.AddPasswordAsync(user, nuevaPassword);
            if (addResult.Succeeded)
            {
                TempData["MensajeExito"] = $"Contraseña actualizada correctamente para {user.Email}.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var error in addResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View();
        }

        // POST: Usuarios/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // Evitar que el administrador principal se borre a sí mismo por accidente
            if (user.Email == "admin@restaurante.com")
            {
                TempData["Error"] = "No se puede eliminar al usuario administrador principal.";
                return RedirectToAction(nameof(Index));
            }

            await _userManager.DeleteAsync(user);
            return RedirectToAction(nameof(Index));
        }
    }
}