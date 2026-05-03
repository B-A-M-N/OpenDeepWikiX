using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Sessions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Sessions;

/// <summary>
/// Property-based tests for session lookup/creation idempotency.
/// Feature: multi-platform-agent-chat, Property 6: Session lookup/Create idempotency
/// Validates: Requirements 6.2
/// </summary>
public class SessionIdempotencyPropertyTests
{
    /// <summary>
    /// Generate valid userID
    /// </summary>
    private static Gen<string> GenerateValidUserId()
    {
        return Gen.Elements(
            "user123",
            "test_user_456",
            "platform_user_789",
            "U12345678",
            "user_abc_def"
        );
    }
    
    /// <summary>
    /// Generate valid platform identifier
    /// </summary>
    private static Gen<string> GenerateValidPlatform()
    {
        return Gen.Elements(
            "feishu",
            "qq",
            "wechat",
            "test",
            "custom"
        );
    }
    
    /// <summary>
    /// Create for testing SessionManager
    /// </summary>
    private static SessionManager CreateSessionManager(TestDbContext context)
    {
        var logger = new LoggerFactory().CreateLogger<SessionManager>();
        var options = Options.Create(new SessionManagerOptions
        {
            MaxHistoryCount = 100,
            SessionExpirationMinutes = 30,
            CacheExpirationMinutes = 10,
            EnableCache = true
        });
        
        return new SessionManager(context, logger, options);
    }

    /// <summary>
    /// Property 6: Session lookup/Create idempotency
    /// For any User identifier and platform combination，Multiple calls GetOrCreateSession should return the same session instance（Same SessionId）。
    /// Validates: Requirements 6.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GetOrCreateSession_ShouldBeIdempotent()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context);
                
                // First call
                var session1 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                // Second call
                var session2 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                // Third call
                var session3 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                // All calls should return the same SessionId
                return session1.SessionId == session2.SessionId &&
                       session2.SessionId == session3.SessionId;
            });
    }
    
    /// <summary>
    /// Property 6: Session lookup/Create idempotency
    /// For any User identifier and platform combination，GetOrCreateSession Returned session should contain correct user and platform info。
    /// Validates: Requirements 6.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GetOrCreateSession_ShouldReturnCorrectUserAndPlatform()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context);
                
                var session = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                return session.UserId == userId && session.Platform == platform;
            });
    }
    
    /// <summary>
    /// Property 6: Session lookup/Create idempotency
    /// For any Different user ID or platform combinations，GetOrCreateSession should return different sessions。
    /// Validates: Requirements 6.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GetOrCreateSession_DifferentUserOrPlatform_ShouldReturnDifferentSessions()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId1, userId2, platform) =>
            {
                // Skip cases with identical users
                if (userId1 == userId2) return true;
                
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context);
                
                var session1 = manager.GetOrCreateSessionAsync(userId1, platform).Result;
                var session2 = manager.GetOrCreateSessionAsync(userId2, platform).Result;
                
                // Different users should return different sessions
                return session1.SessionId != session2.SessionId;
            });
    }

    /// <summary>
    /// Property 6: Session lookup/Create idempotency
    /// For any Newly created session，Status should be Active。
    /// Validates: Requirements 6.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property NewSession_ShouldHaveActiveState()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context);
                
                var session = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                return session.State == SessionState.Active;
            });
    }
    
    /// <summary>
    /// Property 6: Session lookup/Create idempotency
    /// For any Newly created session，History messages should be empty。
    /// Validates: Requirements 6.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property NewSession_ShouldHaveEmptyHistory()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context);
                
                var session = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                return session.History.Count == 0;
            });
    }
    
    /// <summary>
    /// Property 6: Session lookup/Create idempotency
    /// For any Session，Through GetSessionAsync Get should return the same session。
    /// Validates: Requirements 6.2
    /// </summary>
    [Property(MaxTest = 100)]
    public Property GetSession_ShouldReturnSameSession()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context);
                
                var session1 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                var session2 = manager.GetSessionAsync(session1.SessionId).Result;
                
                return session2 != null &&
                       session1.SessionId == session2.SessionId &&
                       session1.UserId == session2.UserId &&
                       session1.Platform == session2.Platform;
            });
    }
}
