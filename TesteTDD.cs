using Castle.Core.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using Portfolio.Classes;
using Portfolio.Conexao;
using Portfolio.Config;
using Portfolio.Tabelas;

namespace PortfolioTest
{
    public class TesteTDD
    {
        private Usuarios usuario = new Usuarios()
        {
            Id = 1,
            Email = "Test",
            Name = "Ronaldo",
            Password = "4002",
            Role = "Admin",
            Ip = "127.0.0.1"
        };

        private TokenValidation validation = new TokenValidation
        {
            Email = "Test",
            RefreshToken = "Qualquercoisa"
        };

        [Fact]
        public async Task Adicionar()
        {
            var cancellationToken = new CancellationTokenSource();
            var token = cancellationToken.Token;

            var options = new DbContextOptionsBuilder<AppDbContext>()
                            .UseInMemoryDatabase("Adicionar")
                            .Options;

            using var context = new AppDbContext(options);

            await context.Usuarios.AddAsync(usuario, token);
            await context.SaveChangesAsync(token);

            var UsuarioEncontrado = await context.Usuarios.FirstOrDefaultAsync(p => p.Name == usuario.Name);
            Assert.NotNull(UsuarioEncontrado);
            Assert.Equal("Ronaldo", UsuarioEncontrado.Name);
        }

        [Fact]
        public async Task Logar()
        {
            var cancellationToken = new CancellationTokenSource();
            var token = cancellationToken.Token;

            var passwordHash = new PasswordHasher<Usuarios>();
            var hash = new Hash(passwordHash);

            var SenhaCryp = hash.Hashar(usuario.Password);

            var NovoUser = new Usuarios
            {
                Id = 1,
                Email = "Test",
                Name = "Ronaldo",
                Password = SenhaCryp,
                Role = "Admin",
                Ip = "127.0.0.1"
            };

            var options = new DbContextOptionsBuilder<AppDbContext>()
                            .UseInMemoryDatabase("Logar")
                            .Options;

            using var context = new AppDbContext(options);

            await context.Usuarios.AddAsync(NovoUser, token);
            await context.SaveChangesAsync(token);

            var usuarioEncontrado = await context.Usuarios.FirstOrDefaultAsync(p => p.Name == NovoUser.Name && p.Password == NovoUser.Password);
            var verificar = hash.Verificar(usuario.Password, SenhaCryp);

            Assert.NotNull(usuarioEncontrado);
            Assert.Equal(NovoUser.Name, usuarioEncontrado.Name);
            Assert.NotEqual(usuario.Password, usuarioEncontrado.Password);
            Assert.Equal(NovoUser.Password, usuarioEncontrado.Password);
            Assert.True(verificar);
        }

        [Fact]
        public async Task Projetos()
        {
            var tabela = new TabelaPrincipal()
            { 
                Id = 1,
                Descricao = "test",
                Titulo = "Ronaldo",
                Image = "fds",
                Urls = "qualqueruma"
            };

            var cancellationToken = new CancellationToken();

            var options = new DbContextOptionsBuilder()
                            .UseInMemoryDatabase("Projeto")
                            .Options;

            var context = new AppDbContext(options);

            await context.Projeto.AddAsync(tabela);
            await context.SaveChangesAsync();

            var logger = new Mock<ILogger<Projeto>>();

            var memorycache = new Mock<IMemoryCache>();
            var cacheDict = new Dictionary<object, object>();
            memorycache.Setup(mc => mc.TryGetValue(It.IsAny<object>(), out It.Ref<object>.IsAny))
           .Returns((object key, out object value) =>
           {
               if (cacheDict.TryGetValue(key, out var cachedValue))
               {
                   value = cachedValue;
                   return true;
               }
               value = null!;
               return false;
           });

            memorycache.Setup(mc => mc.CreateEntry(It.IsAny<object>()))
           .Returns((object key) =>
           {
               var entryMock = new Mock<ICacheEntry>();
               entryMock.SetupAllProperties();
               entryMock.Setup(e => e.Dispose())
                        .Callback(() =>
                        {
                            cacheDict[key] = entryMock.Object.Value;
                        });
               return entryMock.Object;
           });

            Projeto projeto = new Projeto(logger.Object, context, memorycache.Object);

            var result = await projeto.Todos(1, 10, cancellationToken);

            Assert.NotNull(result.Dados);
            Assert.True(result.success);
        }
    }
}
