using System.IO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiPrimerProyecto.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using MiPrimerProyecto.Models;

[Authorize]
public class ProductosController : Controller
{
   private readonly AppDbContext _context;
   private readonly UserManager<ApplicationUser> _userManager;

    public ProductosController (AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Muestra la lista de productos
    public IActionResult Index ()
    {
        var userId = _userManager.GetUserId(User);
        var productos = _context.Productos.Where(p => p.UsuarioId == userId).ToList();
        return View(productos);
    }

    // Mostrar formulario para crear un producto
    public IActionResult Create ()
    {
        return View();
    }

    [HttpPost]
    public IActionResult Create (Producto producto)
    {
        if (ModelState.IsValid)
        {
        Console.WriteLine(producto);    
            producto.UsuarioId = _userManager.GetUserId(User);
            _context.Productos.Add(producto);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }
foreach (var error in ModelState)
{
    foreach (var subError in error.Value.Errors)
    {
        Console.WriteLine($"Error en {error.Key}: {subError.ErrorMessage}");
    }
}

        return View(producto);
    }

    public IActionResult Edit (int? id)
    {
        if (id == null)
            return NotFound();
        
        var producto = _context.Productos.Find(id);
        if (producto == null)
            return NotFound();

        return View(producto);
    }

    [HttpPost]
    public IActionResult Edit (int id, Producto producto)
    {
        if (id != producto.Id)
            return NotFound();

        /* if (ModelState.IsValid)
        {
            _context.Update(producto);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        } */
        if (ModelState.IsValid)
    {
        // Recuperar el producto original
        var productoExistente = _context.Productos.AsNoTracking().FirstOrDefault(p => p.Id == id);
        if (productoExistente == null)
            return NotFound();

        // Asegurarse de mantener el UsuarioId
        producto.UsuarioId = productoExistente.UsuarioId;

        _context.Update(producto);
        _context.SaveChanges();
        return RedirectToAction(nameof(Index));
    }
        return View(producto);
    }

    public async Task<IActionResult> Delete (int? id)
    {
        
        if (id == null)
            return NotFound();
        
        var producto = _context.Productos.Find(id);
        if (producto == null)
            return NotFound();

        var user = await _userManager.GetUserAsync(User);
        var esAdmin = await _userManager.IsInRoleAsync(user, "Admin");

        /* if (esAdmin)
            return RedirectToAction("Productos", "Admin"); */


        return View(producto);
    }


    // Revisar con Admin, la vista de confirmación no carga
    //Probar graficos con productos que si tienen fecha
    [HttpPost]
    public async Task<IActionResult> DeleteConfirmed (int? id)
    {
        if (id == null)
            return NotFound();
        
        var producto = await _context.Productos.FindAsync(id);
        if (producto == null)
            return NotFound();

        _context.Productos.Remove(producto);
        await _context.SaveChangesAsync();

        var user = await _userManager.GetUserAsync(User);
        var esAdmin = await _userManager.IsInRoleAsync(user, "Admin");

        if (esAdmin)
            return RedirectToAction("Productos", "Admin");

        return RedirectToAction(nameof(Index));
    }
}


