using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Parqueadero.Services.Interfaces;

namespace Parqueadero.Controllers.Api;

[Route("api/Auth")]
[ApiController]
public class AuthApiController : ControllerBase
{
    private readonly IAutenticacionServicio _autenticacionServicio;

    public AuthApiController(IAutenticacionServicio autenticacionServicio)
    {
        _autenticacionServicio = autenticacionServicio;
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
        string? correo = User.FindFirst("Correo")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
        object? usuario = null;
        if (!string.IsNullOrEmpty(correo))
        {
            var u = await _autenticacionServicio.ObtenerUsuarioPorEmail(correo);
            if (u != null)
            {
                usuario = new { u.Id, u.Nombre, u.Correo, u.Rol, u.EmpresaId };
            }
        }

        return Ok(new { claims, usuario });
    }
}
