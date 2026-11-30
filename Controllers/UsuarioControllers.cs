using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Projeto_Bibliotec_MVC_tarde.Data;
using Projeto_Bibliotec_MVC_tarde.Models;

namespace Projeto_Bibliotec_MVC_tarde.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

    private readonly IWebHostEnvironment _environment;

    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(
        AppDbContext context,
        IWebHostEnvironment environment,
        IPasswordHasher<Usuario> passwordHasher)
        {
        _context = context;
        _environment = environment;
        _passwordHasher = passwordHasher;
}

private async Task CarregarCursos()
    {
        ViewBag.Cursos = await _context.Curso
        .OrderBy(c => c.Nome)
        .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        await CarregarCursos();


        return View (new CadastrarUsuarioViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if(model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuario invalido");
        }
        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if(emailExiste)
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }

        if(model.TipoUsuario == "Aluno")
        {
            if(String.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matrícula", "Informe a matrícula");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);
        if(matriculaExiste)
        {
            ModelState.AddModelError("matrícula", "Esta matricula já está cadastrado.");
        }
            }

        if(!model.DataNascimento.HasValue)
        {
            ModelState.AddModelError("Data", "Esta data é invalida.");
        }

        bool CursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);
        if(!CursoExiste)
        {
            ModelState.AddModelError("Curso", "Este curso é invalido.");
        }
        }
    }
}