using FluentAssertions;
using GetWorkDone.Domain.SharedKernel;

namespace GetWorkDone.UnitTests.SharedKernel;

public sealed class PagedResultTests
{
    [Fact]
    public void TotalPages_RoundsUp()
    {
        var page = new PagedResult<int>([1, 2, 3], page: 1, pageSize: 3, totalCount: 10);

        page.TotalPages.Should().Be(4);
    }

    [Fact]
    public void TotalPages_IsZero_WhenEmpty()
    {
        var page = new PagedResult<int>([], page: 1, pageSize: 20, totalCount: 0);

        page.TotalPages.Should().Be(0);
        page.HasNext.Should().BeFalse();
        page.HasPrevious.Should().BeFalse();
    }

    [Fact]
    public void Navigation_Flags_ReflectPosition()
    {
        var middle = new PagedResult<int>([1], page: 2, pageSize: 10, totalCount: 30);

        middle.HasPrevious.Should().BeTrue();
        middle.HasNext.Should().BeTrue();
    }

    [Fact]
    public void Constructor_RejectsInvalidArguments()
    {
        var badPage = () => new PagedResult<int>([], page: 0, pageSize: 10, totalCount: 0);
        var badSize = () => new PagedResult<int>([], page: 1, pageSize: 0, totalCount: 0);
        var badCount = () => new PagedResult<int>([], page: 1, pageSize: 10, totalCount: -1);

        badPage.Should().Throw<ArgumentOutOfRangeException>();
        badSize.Should().Throw<ArgumentOutOfRangeException>();
        badCount.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Empty_Factory_ProducesEmptyFirstPage()
    {
        var page = PagedResult.Empty<string>(25);

        page.Items.Should().BeEmpty();
        page.Page.Should().Be(1);
        page.PageSize.Should().Be(25);
        page.TotalCount.Should().Be(0);
    }
}

public sealed class PageRequestTests
{
    [Fact]
    public void Defaults_AreSane()
    {
        var request = new PageRequest();

        request.Page.Should().Be(1);
        request.PageSize.Should().Be(PageRequest.DefaultPageSize);
        request.Skip.Should().Be(0);
    }

    [Fact]
    public void PageSize_IsClampedToMaximum()
    {
        // A hostile client must not be able to request an unbounded page.
        new PageRequest(page: 1, pageSize: 100_000).PageSize.Should().Be(PageRequest.MaxPageSize);
    }

    [Fact]
    public void Page_IsClampedToMinimumOne()
    {
        new PageRequest(page: -5, pageSize: 10).Page.Should().Be(1);
    }

    [Fact]
    public void Skip_IsComputedFromPageAndSize()
    {
        new PageRequest(page: 3, pageSize: 20).Skip.Should().Be(40);
    }
}
