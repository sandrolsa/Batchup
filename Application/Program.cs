using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace Batchup
{
    internal static class Program
    {
        // As DLLs de terceiros (Guna, MySql.Data, TaskScheduler...) são embutidas no Batchup.exe
        // durante o build (ver Batchup.csproj) e carregadas daqui, sem precisar de arquivos ao lado do exe.
        private static readonly Dictionary<string, Assembly> _carregadas =
            new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

        [STAThread]
        static void Main()
        {
            // Registra o resolvedor ANTES de qualquer tipo que dependa das DLLs embutidas ser usado.
            AppDomain.CurrentDomain.AssemblyResolve += ResolverAssemblyEmbutido;
            Executar();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Executar()
        {
            System.Windows.Forms.Application.EnableVisualStyles();
            System.Windows.Forms.Application.SetCompatibleTextRenderingDefault(false);
            System.Windows.Forms.Application.Run(new Forms.FrmPrincipal());
        }

        private static Assembly ResolverAssemblyEmbutido(object sender, ResolveEventArgs args)
        {
            var nome = new AssemblyName(args.Name).Name;

            // Recursos localizados (satélites) não são embutidos: usa os textos padrão.
            if (nome.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
                return null;

            lock (_carregadas)
            {
                if (_carregadas.TryGetValue(nome, out var existente))
                    return existente;

                using (var stream = typeof(Program).Assembly.GetManifestResourceStream("lib." + nome + ".dll"))
                {
                    if (stream == null)
                        return null;

                    using (var ms = new MemoryStream())
                    {
                        stream.CopyTo(ms);
                        var assembly = Assembly.Load(ms.ToArray());
                        _carregadas[nome] = assembly;
                        return assembly;
                    }
                }
            }
        }
    }
}
