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


        return View(new CadastrarUsuarioViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuario invalido");
        }
        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }

        if (model.TipoUsuario == "Aluno")
        {
            if (String.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matrícula", "Informe a matrícula");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);
                if (matriculaExiste)
                {
                    ModelState.AddModelError("matrícula", "Esta matricula já está cadastrado.");
                }
            }

            if (!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNascimento", "Esta data é invalida.");
            }

            bool CursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);
            if (!CursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Este curso é invalido.");
            }
        }

        if (model.TipoUsuario == "Administrador")
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF");
            }
            else
            {
                bool NIFExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);
                if (NIFExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está cadastrado.");
                }
            }
        }

        if (model.Foto != null)
        {
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();
            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };
            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "Formato de imagem não permitido.");
            }
        }

        if (!ModelState.IsValid)
        {
            await CarregarCursos();
            return View(model);
        }

        Usuario usuario = new Usuario
        {
            Nome = model.Nome,
            Email = model.Email,
            DataCadastro = DateTime.Now,
            Excluido = false,
        };
        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

        if (model.Foto != null)
        {
            var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");

            Directory.CreateDirectory(pasta);

            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();
            var nomeArquivo = Guid.NewGuid().ToString() + extensao;

            var caminho = Path.Combine(pasta, nomeArquivo);
            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                await model.Foto.CopyToAsync(stream);
            }
            //define o caminho da foto do usuário no banco de dados
            usuario.CaminhoFoto = "imgs/usuarios/" + nomeArquivo;
            //adiciona o usuário ao contexto do banco de dados
        }
            _context.Usuario.Add(usuario);

            if (model.TipoUsuario == "Aluno")
            {
                Aluno aluno = new Aluno
                {
                    IdAlunoNavigation = usuario,
                    Matricula = model.Matricula!,
                    Celular = model.Celular,
                    DataNascimento = model.DataNascimento!.Value,
                    IdCurso = model.IdCurso!.Value,
                    EmailVerificado = false
                };
                _context.Aluno.Add(aluno);
            }

            if (model.TipoUsuario == "Administrador")
            {
                Administrador administrador = new Administrador
                {
                    IdAdministradorNavigation = usuario,
                    NIF = model.NIF!,
                    NivelAcesso = 1
                };
                _context.Administrador.Add(administrador);
            }
            //salva as alterações no banco de dados
            await _context.SaveChangesAsync();
            //armazena uma mensagem de sucesso na TempData para exibir na próxima requisição
            TempData["Sucesso"] = "Usuário cadastrado com sucesso";
            return RedirectToAction("Index");
    }
}