using System.Reflection;
using Evently.ArchitectureTests.Abstractions;
using NetArchTest.Rules;

namespace Evently.ArchitectureTests.Layers;

public class ModuleTests : BaseTest
{
    [Fact]
    public void UsersModule_ShouldNoHaveDependencyOn_AnyOtherModule()
    {
        string[] otherModules =
        [
            OrganizationsNamespace,
            EventsNamespace,
            TicketingNamespace,
            PaymentsNamespace,
            AttendanceNamespace
        ];
        string[] integrationEventsModules =
        [
            OrganizationsIntegrationEventsNamespace,
            EventsIntegrationEventsNamespace,
            TicketingIntegrationEventsNamespace,
            PaymentsIntegrationEventsNamespace,
            AttendanceIntegrationEventsNamespace
        ];
        List<Assembly> usersAssemblies = GetModuleAssemblies(
            Assembly.GetExecutingAssembly(),
            UsersModule,
            UsersIntegrationEventsNamespace);

        Types.InAssemblies(usersAssemblies)
            .That()
            .DoNotHaveDependencyOnAny(integrationEventsModules)
            .Should()
            .NotHaveDependencyOnAny(otherModules)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void OrganizationsModule_ShouldNoHaveDependencyOn_AnyOtherModule()
    {
        string[] otherModules =
        [
            UsersNamespace,
            EventsNamespace,
            TicketingNamespace,
            PaymentsNamespace,
            AttendanceNamespace
        ];
        string[] integrationEventsModules =
        [
            UsersIntegrationEventsNamespace,
            EventsIntegrationEventsNamespace,
            TicketingIntegrationEventsNamespace,
            PaymentsIntegrationEventsNamespace,
            AttendanceIntegrationEventsNamespace
        ];
        List<Assembly> organizationsAssemblies = GetModuleAssemblies(
            Assembly.GetExecutingAssembly(),
            OrganizationsModule,
            OrganizationsIntegrationEventsNamespace);

        Types.InAssemblies(organizationsAssemblies)
            .That()
            .DoNotHaveDependencyOnAny(integrationEventsModules)
            .Should()
            .NotHaveDependencyOnAny(otherModules)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void EventsModule_ShouldNoHaveDependencyOn_AnyOtherModule()
    {
        string[] otherModules =
        [
            UsersNamespace,
            OrganizationsNamespace,
            TicketingNamespace,
            PaymentsNamespace,
            AttendanceNamespace
        ];
        string[] integrationEventsModules =
        [
            UsersIntegrationEventsNamespace,
            OrganizationsIntegrationEventsNamespace,
            TicketingIntegrationEventsNamespace,
            PaymentsIntegrationEventsNamespace,
            AttendanceIntegrationEventsNamespace
        ];
        List<Assembly> eventsAssemblies = GetModuleAssemblies(
            Assembly.GetExecutingAssembly(),
            EventsModule,
            EventsIntegrationEventsNamespace);

        Types.InAssemblies(eventsAssemblies)
            .That()
            .DoNotHaveDependencyOnAny(integrationEventsModules)
            .Should()
            .NotHaveDependencyOnAny(otherModules)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void TicketingModule_ShouldNoHaveDependencyOn_AnyOtherModule()
    {
        string[] otherModules =
        [
            UsersNamespace,
            OrganizationsNamespace,
            EventsNamespace,
            PaymentsNamespace,
            AttendanceNamespace
        ];
        string[] integrationEventsModules =
        [
            UsersIntegrationEventsNamespace,
            OrganizationsIntegrationEventsNamespace,
            EventsIntegrationEventsNamespace,
            PaymentsIntegrationEventsNamespace,
            AttendanceIntegrationEventsNamespace
        ];
        List<Assembly> ticketingAssemblies = GetModuleAssemblies(
            Assembly.GetExecutingAssembly(),
            TicketingModule,
            TicketingIntegrationEventsNamespace);

        Types.InAssemblies(ticketingAssemblies)
            .That()
            .DoNotHaveDependencyOnAny(integrationEventsModules)
            .Should()
            .NotHaveDependencyOnAny(otherModules)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void PaymentsModule_ShouldNoHaveDependencyOn_AnyOtherModule()
    {
        string[] otherModules =
        [
            UsersNamespace,
            OrganizationsNamespace,
            EventsNamespace,
            TicketingNamespace,
            AttendanceNamespace
        ];
        string[] integrationEventsModules =
        [
            UsersIntegrationEventsNamespace,
            OrganizationsIntegrationEventsNamespace,
            EventsIntegrationEventsNamespace,
            TicketingIntegrationEventsNamespace,
            AttendanceIntegrationEventsNamespace
        ];
        List<Assembly> paymentsAssemblies = GetModuleAssemblies(
            Assembly.GetExecutingAssembly(),
            PaymentsModule,
            PaymentsIntegrationEventsNamespace);

        Types.InAssemblies(paymentsAssemblies)
            .That()
            .DoNotHaveDependencyOnAny(integrationEventsModules)
            .Should()
            .NotHaveDependencyOnAny(otherModules)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void AttendanceModule_ShouldNoHaveDependencyOn_AnyOtherModule()
    {
        string[] otherModules =
        [
            UsersNamespace,
            OrganizationsNamespace,
            EventsNamespace,
            TicketingNamespace,
            PaymentsNamespace
        ];
        string[] integrationEventsModules =
        [
            UsersIntegrationEventsNamespace,
            OrganizationsIntegrationEventsNamespace,
            EventsIntegrationEventsNamespace,
            TicketingIntegrationEventsNamespace,
            PaymentsIntegrationEventsNamespace
        ];
        List<Assembly> attendanceAssemblies = GetModuleAssemblies(
            Assembly.GetExecutingAssembly(),
            AttendanceModule, 
            AttendanceIntegrationEventsNamespace);
        
        Types.InAssemblies(attendanceAssemblies)
            .That()
            .DoNotHaveDependencyOnAny(integrationEventsModules)
            .Should()
            .NotHaveDependencyOnAny(otherModules)
            .GetResult()
            .ShouldBeSuccessful();
    }
}
