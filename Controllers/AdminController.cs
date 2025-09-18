using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiPrimerProyecto.Data;
using OfficeOpenXml;
using SelectPdf;
using System.IO;
using System.Text;
using MiPrimerProyecto.Models;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public IActionResult TotalProductos()
    {
        var productos = _context.Productos
            .Include(p => p.Usuario)
            .ToList();

        return View(productos);
    }

    /* public async Task<IActionResult> Usuarios()
    {
        var usuarios = await _userManager.Users.ToListAsync();
        return View(usuarios);
    } */

    public async Task<IActionResult> Usuarios(string search = "", int page = 1)
    {
        int pageSize = 5;

        var usuariosQuery = _userManager.Users.AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            usuariosQuery = usuariosQuery.Where(u => u.Email.Contains(search));
        }

        var total = await usuariosQuery.CountAsync();

        var usuarios = await usuariosQuery
            .OrderBy(u => u.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
        ViewBag.CurrentPage = page;
        ViewBag.Search = search;

        return View(usuarios);
    }

    [HttpPost]
    public async Task<IActionResult> CambiarRol(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            await _userManager.RemoveFromRoleAsync(user, "Admin");
            await _userManager.AddToRoleAsync(user, "Usuario");
        }
        else
        {
            await _userManager.RemoveFromRoleAsync(user, "Usuario");
            await _userManager.AddToRoleAsync(user, "Admin");
        }

        return RedirectToAction(nameof(Usuarios));
    }

    public async Task<IActionResult> ConfirmarEliminarUsuario(string userId)
    {
        var usuario = await _userManager.FindByIdAsync(userId);
        return View(usuario);
    }

    [HttpPost]
    public async Task<IActionResult> EliminarUsuario(string userId)
    {
        var usuario = await _userManager.FindByIdAsync(userId);
        await _userManager.DeleteAsync(usuario);

        return RedirectToAction(nameof(Usuarios));
    }

    public async Task<IActionResult> ProductosPorUsuario(string userId)
    {
        var usuario = await _userManager.FindByIdAsync(userId);
        if (usuario == null) return NotFound();

        var productos = _context.Productos
            .Include(p => p.Usuario)
            .Where(p => p.UsuarioId == userId)
            .ToList();

        ViewBag.UsarioEmail = usuario.Email;

        return View(productos);
    }

    public async Task<IActionResult> Dashboard()
    {
        var totalUsuarios = await _userManager.Users.CountAsync();
        var totalProductos = await _context.Productos.CountAsync();
        var admins = await _userManager.GetUsersInRoleAsync("Admin");

        ViewBag.TotalUsuarios = totalUsuarios;
        ViewBag.totalProductos = totalProductos;
        ViewBag.TotalAdmins = admins.Count;

        return View();
    }

    public IActionResult Productos(string search = "", int page = 1)
    {
        int pageSize = 5;

        var productosQuery = _context.Productos
            .Include(p => p.Usuario)
            .AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            productosQuery = productosQuery.Where(p => p.Name.Contains(search));
        }

        var total = productosQuery.Count();

        var productos = productosQuery
            .OrderBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
        ViewBag.CurrentPage = page;
        ViewBag.Search = search;

        return View(productos);
    }

    [HttpGet]
    public IActionResult ExportarProductosExcel()
    {
        var productos = _context.Productos.Include(p => p.Usuario).ToList();

        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        using var package = new ExcelPackage();
        var worksheet = package.Workbook.Worksheets.Add("Productos");

        // Encabezados
        worksheet.Cells[1, 1].Value = "ID";
        worksheet.Cells[1, 2].Value = "Nombre";
        worksheet.Cells[1, 3].Value = "Precio";
        worksheet.Cells[1, 4].Value = "Usuario";

        // Datos
        for (int i = 0; i < productos.Count; i++)
        {
            worksheet.Cells[i + 2, 1].Value = productos[i].Id;
            worksheet.Cells[i + 2, 2].Value = productos[i].Name;
            worksheet.Cells[i + 2, 3].Value = productos[i].Precio;
            worksheet.Cells[i + 2, 4].Value = productos[i].Usuario;
        }

        var stream = new MemoryStream(package.GetAsByteArray());

        return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "productos.xlsx");
    }

    [HttpGet]
    public IActionResult ExportarProductosPdf()
    {
        var productos = _context.Productos.Include(p => p.Usuario).ToList();

        var html = new StringBuilder();
        html.Append("<h2>Listado de productos</h2>");
        html.Append("<table border='1' style='width:100%; border-collapse:collapse;'>");
        html.Append("<tr><th>Nombre</th><th>Precio</th><th>Usuario</th></tr>");

        foreach (var p in productos)
        {
            html.Append($"<tr><td>{p.Name}</td><td style='text-align:center;'>{p.Precio}</td><td style='text-align:center;'>{p.Usuario?.Email}</td></tr>");
        }

        html.Append("</table>");

        HtmlToPdf converter = new();
        PdfDocument doc = converter.ConvertHtmlString(html.ToString());
        var pdf = doc.Save();
        doc.Close();

        return File(pdf, "application/pdf", "productos.pdf");

    }

    public IActionResult Estadisticas(DateTime? desde, DateTime? hasta)
    {
        var query = _context.Productos.AsQueryable();

        if (desde.HasValue)
            query = query.Where(p => p.FechaCreacion >= desde.Value);

        if (hasta.HasValue)
        {
            var finalDia = hasta.Value.Date.AddDays(1).AddTicks(-1);
            query = query.Where(p => p.FechaCreacion <= finalDia);
        }

        var datos = query
            .AsEnumerable()
            .GroupBy(p => p.FechaCreacion.Date)
            .Select(g => new
            {
                Fecha = g.Key.ToString("yyyy-MM-dd"),
                Total = g.Count()
            })
            .OrderBy(g => g.Fecha)
            .ToList();

        ViewBag.Labels = datos.Select(d => d.Fecha).ToList();
        ViewBag.Values = datos.Select(d => d.Total).ToList();
        ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");

        return View();
    }

    public IActionResult UsuariosRegistradosPorFecha(DateTime? desde, DateTime? hasta)
    {
        var query = _userManager.Users.AsQueryable();

        if (desde.HasValue)
            query = query.Where(u => u.FechaRegistro >= desde.Value);

        if (hasta.HasValue)
            query = query.Where(u => u.FechaRegistro <= hasta.Value);

        var datos = query
            .AsEnumerable()
            .GroupBy(u => u.FechaRegistro.Date)
            .Select(g => new
            {
                Fecha = g.Key.ToString("yyy-MM-dd"),
                Total = g.Count()
            })
            .OrderBy(g => g.Fecha)
            .ToList();

        ViewBag.Labels = datos.Select(d => d.Fecha).ToList();
        ViewBag.Values = datos.Select(d => d.Total).ToList();
        ViewBag.Desde = desde?.ToString("yyyy-MM-dd");
        ViewBag.Hasta = hasta?.ToString("yyyy-MM-dd");

        return View();
    }
}