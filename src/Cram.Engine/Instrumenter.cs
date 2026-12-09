using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Cram.Engine;

/// <summary>
/// Inserts <c>Cram.Sandbox.Guard.Tick()</c> at the top of every loop body and every method
/// and local function in the learner's code, so a loop that never ends can be stopped and
/// recursion that goes too deep fails with a message instead of crashing the app.
/// </summary>
static class Instrumenter
{
    public static SyntaxTree Apply(SyntaxTree tree)
    {
        var root = new GuardRewriter().Visit(tree.GetRoot());
        return CSharpSyntaxTree.Create((CSharpSyntaxNode)root, (CSharpParseOptions)tree.Options, tree.FilePath, tree.Encoding);
    }

    sealed class GuardRewriter : CSharpSyntaxRewriter
    {
        static StatementSyntax Tick() =>
            ParseStatement("global::Cram.Sandbox.Guard.Tick();");

        static BlockSyntax Prepend(StatementSyntax body) => body is BlockSyntax block
            ? block.WithStatements(block.Statements.Insert(0, Tick()))
            : Block(Tick(), body);

        public override SyntaxNode? VisitWhileStatement(WhileStatementSyntax node)
        {
            var visited = (WhileStatementSyntax)base.VisitWhileStatement(node)!;
            return visited.WithStatement(Prepend(visited.Statement));
        }

        public override SyntaxNode? VisitDoStatement(DoStatementSyntax node)
        {
            var visited = (DoStatementSyntax)base.VisitDoStatement(node)!;
            return visited.WithStatement(Prepend(visited.Statement));
        }

        public override SyntaxNode? VisitForStatement(ForStatementSyntax node)
        {
            var visited = (ForStatementSyntax)base.VisitForStatement(node)!;
            return visited.WithStatement(Prepend(visited.Statement));
        }

        public override SyntaxNode? VisitForEachStatement(ForEachStatementSyntax node)
        {
            var visited = (ForEachStatementSyntax)base.VisitForEachStatement(node)!;
            return visited.WithStatement(Prepend(visited.Statement));
        }

        public override SyntaxNode? VisitForEachVariableStatement(ForEachVariableStatementSyntax node)
        {
            var visited = (ForEachVariableStatementSyntax)base.VisitForEachVariableStatement(node)!;
            return visited.WithStatement(Prepend(visited.Statement));
        }

        public override SyntaxNode? VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!;
            if (visited.Body is { } body)
                return visited.WithBody(Prepend(body));
            if (visited.ExpressionBody is { } arrow && ToBlock(arrow.Expression, visited.ReturnType, visited.Modifiers) is { } block)
                return visited.WithExpressionBody(null).WithSemicolonToken(default).WithBody(block);
            return visited;
        }

        public override SyntaxNode? VisitLocalFunctionStatement(LocalFunctionStatementSyntax node)
        {
            var visited = (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(node)!;
            if (visited.Body is { } body)
                return visited.WithBody(Prepend(body));
            if (visited.ExpressionBody is { } arrow && ToBlock(arrow.Expression, visited.ReturnType, visited.Modifiers) is { } block)
                return visited.WithExpressionBody(null).WithSemicolonToken(default).WithBody(block);
            return visited;
        }

        public override SyntaxNode? VisitConstructorDeclaration(ConstructorDeclarationSyntax node)
        {
            var visited = (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!;
            return visited.Body is { } body ? visited.WithBody(Prepend(body)) : visited;
        }

        /// <summary>Turns <c>=&gt; expr</c> into <c>{ Tick(); return expr; }</c>, or a statement when nothing is returned.</summary>
        static BlockSyntax? ToBlock(ExpressionSyntax expression, TypeSyntax returnType, SyntaxTokenList modifiers)
        {
            if (returnType is RefTypeSyntax) return null;
            if (expression is ThrowExpressionSyntax thrown)
                return Block(Tick(), ThrowStatement(thrown.Expression));

            var name = returnType switch
            {
                PredefinedTypeSyntax p => p.Keyword.Text,
                IdentifierNameSyntax i => i.Identifier.Text,
                QualifiedNameSyntax q => q.Right is IdentifierNameSyntax r ? r.Identifier.Text : "",
                _ => "",
            };
            var isAsync = modifiers.Any(SyntaxKind.AsyncKeyword);
            var returnsNothing = name == "void" || (isAsync && name is "Task" or "ValueTask");
            return returnsNothing
                ? Block(Tick(), ExpressionStatement(expression))
                : Block(Tick(), ReturnStatement(expression));
        }
    }
}
