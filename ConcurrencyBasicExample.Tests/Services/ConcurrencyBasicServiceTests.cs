using System;
using System.Linq;
using System.Threading.Tasks;
using ConcurrencyBasicExample.Application.Services;
using ConcurrencyBasicExample.Application.ViewModel;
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

        [Fact(DisplayName = "GetListAsync - kayit yokken SampleItems bos liste")]
        public async Task GetListAsync_WhenEmpty_ReturnsEmptySampleItems()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            var sut = new ConcurrencyBasicService(context);

            var result = await sut.GetListAsync();

            result.Should().NotBeNull();
            result.SampleItems.Should().NotBeNull();
            result.SampleItems.Should().BeEmpty();
        }

        [Fact(DisplayName = "GetListAsync - kayitlar eslenen SampleItem listesine doner")]
        public async Task GetListAsync_WhenHasItems_ReturnsMappedSampleItems()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            context.ConcurrencyBasics.AddRange(
                new ConcurrencyBasic { Name = "A", Lastname = "One", Age = 10 },
                new ConcurrencyBasic { Name = "B", Lastname = "Two", Age = 20 });
            await context.SaveChangesAsync();

            var sut = new ConcurrencyBasicService(context);
            var result = await sut.GetListAsync();

            result.SampleItems.Should().HaveCount(2);
            var ordered = result.SampleItems.OrderBy(x => x.Name).ToList();
            ordered[0].Name.Should().Be("A");
            ordered[0].Lastname.Should().Be("One");
            ordered[0].Age.Should().Be(10);
            ordered[1].Name.Should().Be("B");
            ordered[1].Lastname.Should().Be("Two");
            ordered[1].Age.Should().Be(20);
        }

        [Fact(DisplayName = "CreateItemAsync - kayit veritabanina yazilir")]
        public async Task CreateItemAsync_PersistsEntityWithCorrectFields()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            var sut = new ConcurrencyBasicService(context);
            var request = new ConcurrencySampleRequestViewModel
            {
                Name = "Alan",
                Lastname = "Turing",
                Age = 41
            };

            await sut.CreateItemAsync(request);

            var stored = await context.ConcurrencyBasics.SingleAsync();
            stored.Name.Should().Be("Alan");
            stored.Lastname.Should().Be("Turing");
            stored.Age.Should().Be(41);
        }

        [Fact(DisplayName = "GetItemByIdAsync - kayit yokken null doner")]
        public async Task GetItemByIdAsync_WhenNotFound_ReturnsNull()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            var sut = new ConcurrencyBasicService(context);

            var result = await sut.GetItemByIdAsync(999);

            result.Should().BeNull();
        }

        [Fact(DisplayName = "UpdateItemAsync - kayit varken alanlar guncellenir")]
        public async Task UpdateItemAsync_WhenEntityExists_UpdatesPersistedValues()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            var entity = new ConcurrencyBasic { Name = "Old", Lastname = "Name", Age = 1 };
            context.ConcurrencyBasics.Add(entity);
            await context.SaveChangesAsync();

            var sut = new ConcurrencyBasicService(context);
            await sut.UpdateItemAsync(new SampleItem
            {
                Id = entity.Id,
                Name = "New",
                Lastname = "Value",
                Age = 99
            });

            await context.Entry(entity).ReloadAsync();
            entity.Name.Should().Be("New");
            entity.Lastname.Should().Be("Value");
            entity.Age.Should().Be(99);
        }

        [Fact(DisplayName = "UpdateItemAsync - kayit yokken ArgumentNullException")]
        public async Task UpdateItemAsync_WhenEntityMissing_ThrowsArgumentNullException()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            await using var context = new ApplicationDbContext(options);
            var sut = new ConcurrencyBasicService(context);

            var ex = await Assert.ThrowsAsync<ArgumentNullException>(() =>
                sut.UpdateItemAsync(new SampleItem { Id = 42, Name = "X", Lastname = "Y", Age = 1 }));

            ex.ParamName.Should().Be(nameof(ConcurrencyBasic));
        }
    }
}
