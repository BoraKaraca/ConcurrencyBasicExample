using System;
using System.Threading.Tasks;
using ConcurrencyBasicExample.Application.Services;
using ConcurrencyBasicExample.Domain.Entities;
using ConcurrencyBasicExample.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using Xunit.Abstractions;

namespace ConcurrencyBasicExample.Tests.Services
{
    public class ConcurrencyBasicServiceTests
    {
        private readonly ITestOutputHelper _output;

        public ConcurrencyBasicServiceTests(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact(DisplayName = "GetItemByIdAsync - kayit varken eslenen SampleItem doner")]
        public async Task GetItemByIdAsync_WhenEntityExists_ReturnsMappedSampleItem()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            var entity = new ConcurrencyBasic
            {
                Name = "Ada",
                Lastname = "Lovelace",
                Age = 36
            };
            context.ConcurrencyBasics.Add(entity);
            await context.SaveChangesAsync();
            _output.WriteLine("Arrange: InMemory DB; kayit Id={0}, Ad={1} {2}, Yas={3}", entity.Id, entity.Name, entity.Lastname, entity.Age);

            var sut = new ConcurrencyBasicService(context);
            var result = await sut.GetItemByIdAsync(entity.Id);
            _output.WriteLine("Act: GetItemByIdAsync({0}) tamamlandi.", entity.Id);

            result.Should().NotBeNull();
            result!.Id.Should().Be(entity.Id);
            result.Name.Should().Be("Ada");
            result.Lastname.Should().Be("Lovelace");
            result.Age.Should().Be(36);
            _output.WriteLine("Assert: Tum alanlar beklenen degerlerle eslesti.");
        }
    }
}
