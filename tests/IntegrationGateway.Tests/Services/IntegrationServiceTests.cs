using FluentAssertions;
using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Models;
using IntegrationGateway.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace IntegrationGateway.Tests.Services;

public class IntegrationServiceTests
{
    private readonly Mock<ICacheService> _mockCacheService;
    private readonly Mock<IRateLimitService> _mockRateLimitService;
    private readonly Mock<IProviderAdapter> _mockProviderAdapter;
    private readonly Mock<ILogger<IntegrationService>> _mockLogger;
    private readonly IntegrationService _integrationService;

    public IntegrationServiceTests()
    {
        _mockCacheService = new Mock<ICacheService>();
        _mockRateLimitService = new Mock<IRateLimitService>();
        _mockProviderAdapter = new Mock<IProviderAdapter>();
        _mockLogger = new Mock<ILogger<IntegrationService>>();

        _mockProviderAdapter.Setup(x => x.ProviderName).Returns("TestProvider");

        _integrationService = new IntegrationService(
            new[] { _mockProviderAdapter.Object },
            _mockCacheService.Object,
            _mockRateLimitService.Object,
            _mockLogger.Object);
    }

    [Fact]
    public async Task ExecuteAsync_WhenRateLimitExceeded_ShouldReturnRateLimitResponse()
    {
        // Arrange
        var request = new IntegrationRequest
        {
            ClientId = "test-client",
            Provider = "TestProvider",
            Endpoint = "test-endpoint"
        };

        _mockRateLimitService
            .Setup(x => x.IsAllowedAsync(request.ClientId, request.Endpoint, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _integrationService.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(429);
        result.ErrorMessage.Should().Be("Rate limit exceeded");
    }

    [Fact]
    public async Task ExecuteAsync_WhenCacheHit_ShouldReturnCachedResponse()
    {
        // Arrange
        var request = new IntegrationRequest
        {
            ClientId = "test-client",
            Provider = "TestProvider",
            Endpoint = "test-endpoint"
        };

        var cachedResponse = new IntegrationResponse
        {
            RequestId = request.RequestId,
            IsSuccess = true,
            StatusCode = 200,
            Data = "cached data"
        };

        _mockRateLimitService
            .Setup(x => x.IsAllowedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockCacheService
            .Setup(x => x.GetAsync<IntegrationResponse>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedResponse);

        // Act
        var result = await _integrationService.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.FromCache.Should().BeTrue();
        result.Data.Should().Be("cached data");
    }

    [Fact]
    public async Task ExecuteAsync_WhenProviderNotFound_ShouldReturnNotFoundResponse()
    {
        // Arrange
        var request = new IntegrationRequest
        {
            ClientId = "test-client",
            Provider = "NonExistentProvider",
            Endpoint = "test-endpoint"
        };

        _mockRateLimitService
            .Setup(x => x.IsAllowedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockCacheService
            .Setup(x => x.GetAsync<IntegrationResponse>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IntegrationResponse?)null);

        // Act
        var result = await _integrationService.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(404);
        result.ErrorMessage.Should().Contain("not found");
    }

    [Fact]
    public async Task ExecuteAsync_WhenSuccessful_ShouldCacheResponse()
    {
        // Arrange
        var request = new IntegrationRequest
        {
            ClientId = "test-client",
            Provider = "TestProvider",
            Endpoint = "test-endpoint"
        };

        var providerResponse = new IntegrationResponse
        {
            RequestId = request.RequestId,
            IsSuccess = true,
            StatusCode = 200,
            Data = "provider data"
        };

        _mockRateLimitService
            .Setup(x => x.IsAllowedAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockCacheService
            .Setup(x => x.GetAsync<IntegrationResponse>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IntegrationResponse?)null);

        _mockProviderAdapter
            .Setup(x => x.ExecuteAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(providerResponse);

        // Act
        var result = await _integrationService.ExecuteAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().Be("provider data");

        _mockCacheService.Verify(
            x => x.SetAsync(It.IsAny<string>(), It.IsAny<IntegrationResponse>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IsHealthyAsync_WhenProviderExists_ShouldReturnProviderHealthStatus()
    {
        // Arrange
        _mockProviderAdapter
            .Setup(x => x.IsHealthyAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _integrationService.IsHealthyAsync("TestProvider");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsHealthyAsync_WhenProviderNotFound_ShouldReturnFalse()
    {
        // Act
        var result = await _integrationService.IsHealthyAsync("NonExistentProvider");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetAvailableProvidersAsync_ShouldReturnAllProviderNames()
    {
        // Act
        var result = await _integrationService.GetAvailableProvidersAsync();

        // Assert
        result.Should().NotBeNull();
        result.Should().Contain("TestProvider");
    }
}