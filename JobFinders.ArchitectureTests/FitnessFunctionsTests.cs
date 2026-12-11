using System.Reflection;

using NetArchTest.Rules;


namespace JobFinders.Tests.Architecture
{
    public class FitnessFunctionsTests
    {
        // Replace these anchor types with one real public class from each project
        private static readonly Assembly DomainAssembly = typeof(JobFinders.Domain.Entities.User).Assembly;
        private static readonly Assembly ApplicationAssembly = typeof(JobFinders.Application.Services.UserManager).Assembly;
        private static readonly Assembly DalAssembly = typeof(JobFinders.DAL.JobFinderDbContext).Assembly;
        private static readonly Assembly ApiAssembly = typeof(Program).Assembly;

        private const string DomainNamespace = "JobFinders.Domain";
        private const string ApplicationNamespace = "JobFinders.Application";
        private const string DalNamespace = "JobFinders.DAL";
        private const string ApiNamespace = "JobFinders.Api";

        [Fact]
        public void Domain_Should_Not_Have_Dependencies_On_Other_Layers()
        {
            var result = Types.InAssembly(DomainAssembly)
                .ShouldNot()
                .HaveDependencyOnAny(
                    ApplicationNamespace,
                    DalNamespace,
                    ApiNamespace,
                    "Microsoft.EntityFrameworkCore",
                    "Microsoft.AspNetCore")
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Application_Should_Not_Depend_On_Api()
        {
            var result = Types.InAssembly(ApplicationAssembly)
                .ShouldNot()
                .HaveDependencyOn(ApiNamespace)
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Application_Should_Not_Depend_On_Concrete_DAL_If_Using_Clean_Architecture()
        {
            // Keep this if IRepository / IUnitOfWork live in Domain or Application.
            // Remove this test if your Application layer intentionally references DAL directly.
            var result = Types.InAssembly(ApplicationAssembly)
                .ShouldNot()
                .HaveDependencyOn(DalNamespace)
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void DAL_Should_Not_Depend_On_Application_Or_Api()
        {
            var result = Types.InAssembly(DalAssembly)
                .ShouldNot()
                .HaveDependencyOnAny(ApplicationNamespace, ApiNamespace)
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Api_Controllers_Should_Not_Depend_On_DAL_Directly()
        {
            // Ensures Vue client requests go through Application services/managers rather than direct DB access
            var result = Types.InAssembly(ApiAssembly)
                .That()
                .ResideInNamespace($"{ApiNamespace}.Controllers")
                .ShouldNot()
                .HaveDependencyOn(DalNamespace)
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Api_Controllers_Should_Have_Controller_Suffix()
        {
            var result = Types.InAssembly(ApiAssembly)
                .That()
                .ResideInNamespace($"{ApiNamespace}.Controllers")
                .And()
                .AreClasses()
                .Should()
                .HaveNameEndingWith("Controller")
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Domain_Types_Should_Reside_In_Domain_Namespace()
        {
            var result = Types.InAssembly(DomainAssembly)
                .Should()
                .ResideInNamespace(DomainNamespace)
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Application_Should_Not_Depend_On_Web_Or_Http_Abstractions()
        {
            // Keeps business logic decoupled from ASP.NET HTTP primitives (HttpContext, IFormFile, ControllerBase, etc.)
            var result = Types.InAssembly(ApplicationAssembly)
                .ShouldNot()
                .HaveDependencyOnAny(
                    "Microsoft.AspNetCore.Mvc",
                    "Microsoft.AspNetCore.Http")
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Application_Should_Not_Depend_On_EntityFrameworkCore()
        {
            // Ensures EF Core queries/DbContext stay isolated inside JobFinders.DAL
            var result = Types.InAssembly(ApplicationAssembly)
                .ShouldNot()
                .HaveDependencyOn("Microsoft.EntityFrameworkCore")
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void DAL_Repositories_Should_Only_Be_Referenced_By_DAL_Or_Api_DI()
        {
            // Prevents Application services/managers from depending on concrete repository implementations
            var result = Types.InAssembly(ApplicationAssembly)
                .ShouldNot()
                .HaveDependencyOn($"{DalNamespace}.Repositories")
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Domain_Should_Not_Depend_On_Infrastructure_Or_Serialization_Libraries()
        {
            // Keeps Domain entities pure (no Newtonsoft, System.Text.Json attributes, or external HTTP clients)
            var result = Types.InAssembly(DomainAssembly)
                .ShouldNot()
                .HaveDependencyOnAny(
                    "Newtonsoft.Json",
                    "System.Text.Json",
                    "System.Net.Http")
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void Api_Controllers_Should_Depend_On_Application_Layer()
        {
            // Ensures controllers actually delegate work to Application managers/services rather than doing raw logic
            var result = Types.InAssembly(ApiAssembly)
                .That()
                .ResideInNamespace($"{ApiNamespace}.Controllers")
                .And()
                .AreClasses()
                .And()
                .AreNotAbstract()
                .Should()
                .HaveDependencyOn(ApplicationNamespace)
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        [Fact]
        public void DTOs_Should_Not_Depend_On_DAL()
        {
            // Ensures request/response models sent to your Vue client never depend on database/EF types
            var result = Types.InAssembly(ApplicationAssembly)
                .That()
                .HaveNameEndingWith("Dto")
                .Or()
                .HaveNameEndingWith("Request")
                .Or()
                .HaveNameEndingWith("Response")
                .ShouldNot()
                .HaveDependencyOn(DalNamespace)
                .GetResult();

            Assert.True(result.IsSuccessful, FormatFailures(result));
        }

        private static string FormatFailures(NetArchTest.Rules.TestResult result)
        {
            return result.FailingTypeNames == null
                ? string.Empty
                : "Architecture violations:\n" + string.Join("\n", result.FailingTypeNames);
        }
    }
}
