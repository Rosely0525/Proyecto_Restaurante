using System.Collections.Generic;

namespace Proyecto_Restaurante.Models
{
    public class UsuarioConRolesViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new List<string>();
    }

    public class CrearUsuarioViewModel
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? RoleSeleccionado { get; set; }
        public List<string> RolesDisponibles { get; set; } = new List<string>();
    }

    public class EditarUsuarioRolesViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? RoleSeleccionado { get; set; }
        public List<string> RolesDisponibles { get; set; } = new List<string>();
    }
}