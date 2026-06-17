using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Fundo.Analyzers
{
    /// <summary>
    /// Enforces the CQRS read/write boundary: a query handler must never depend on the write context.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class QueryHandlerWriteContextAnalyzer : DiagnosticAnalyzer
    {
        public const string DiagnosticId = "FUNDO001";

        private const string QueryHandlerInterfaceName = "IQueryHandler";
        private const string AbstractionsNamespacePrefix = "Fundo.Abstractions";
        private const string ForbiddenDependencyTypeName = "IWriteDbContext";

        private static readonly DiagnosticDescriptor Rule = new(
            id: DiagnosticId,
            title: "Query handler must not depend on the write context",
            messageFormat: "Query handler '{0}' depends on '{1}'; queries must use IReadDbContext only",
            category: "Architecture",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        public override void Initialize(AnalysisContext context)
        {
            context.EnableConcurrentExecution();
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
        }

        private static void AnalyzeNamedType(SymbolAnalysisContext context)
        {
            var namedType = (INamedTypeSymbol)context.Symbol;

            if (namedType.TypeKind != TypeKind.Class)
            {
                return;
            }

            var implementsQueryHandler = namedType.AllInterfaces.Any(IsQueryHandlerInterface);

            if (!implementsQueryHandler)
            {
                return;
            }

            foreach (var constructor in namedType.InstanceConstructors)
            {
                foreach (var parameter in constructor.Parameters)
                {
                    if (parameter.Type.Name != ForbiddenDependencyTypeName)
                    {
                        continue;
                    }

                    var location = parameter.Locations.FirstOrDefault() ?? namedType.Locations.FirstOrDefault();
                    var diagnostic = Diagnostic.Create(
                        Rule,
                        location,
                        namedType.Name,
                        parameter.Type.Name);
                    context.ReportDiagnostic(diagnostic);
                }
            }
        }

        private static bool IsQueryHandlerInterface(INamedTypeSymbol interfaceSymbol)
        {
            var definition = interfaceSymbol.ConstructedFrom;

            return definition.Name == QueryHandlerInterfaceName
                   && definition.ContainingNamespace
                       .ToDisplayString()
                       .StartsWith(AbstractionsNamespacePrefix, System.StringComparison.Ordinal);
        }
    }
}
