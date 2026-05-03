using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenDeepWiki.Chat.Abstractions;
using OpenDeepWiki.Chat.Sessions;
using Xunit;

namespace OpenDeepWiki.Tests.Chat.Sessions;

/// <summary>
/// Property-based tests for session persistence round-trip consistency.
/// Feature: multi-platform-agent-chat, Property 8: Session persistence round-trip consistency
/// Validates: Requirements 6.5
/// </summary>
public class SessionPersistencePropertyTests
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
    /// Generate valid message content
    /// </summary>
    private static Gen<string> GenerateValidContent()
    {
        return Gen.Elements(
            "Hello, world!",
            "This is a test message",
            "Test message",
            "Short",
            "Another message"
        );
    }
    
    /// <summary>
    /// Create for testing SessionManager（Disable cache to test database persistence）
    /// </summary>
    private static SessionManager CreateSessionManager(TestDbContext context, bool enableCache = false)
    {
        var logger = new LoggerFactory().CreateLogger<SessionManager>();
        var options = Options.Create(new SessionManagerOptions
        {
            MaxHistoryCount = 100,
            SessionExpirationMinutes = 30,
            CacheExpirationMinutes = 10,
            EnableCache = enableCache
        });
        
        return new SessionManager(context, logger, options);
    }

    /// <summary>
    /// Property 8: Session persistence round-trip consistency
    /// For any Valid ChatSession，Load after saving to database，UserId And Platform should stay consistent。
    /// Validates: Requirements 6.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionPersistence_UserIdAndPlatform_ShouldBeConsistent()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context, enableCache: false);
                
                // Create session
                var session1 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                var sessionId = session1.SessionId;
                
                // Reload from database
                var session2 = manager.GetSessionAsync(sessionId).Result;
                
                return session2 != null &&
                       session2.UserId == userId &&
                       session2.Platform == platform;
            });
    }
    
    /// <summary>
    /// Property 8: Session persistence round-trip consistency
    /// For any Valid ChatSession，Load after saving to database，State should stay consistent。
    /// Validates: Requirements 6.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionPersistence_State_ShouldBeConsistent()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            Gen.Elements(SessionState.Active, SessionState.Processing, SessionState.Waiting).ToArbitrary(),
            (userId, platform, state) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context, enableCache: false);
                
                // Create session and update status
                var session1 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                session1.UpdateState(state);
                manager.UpdateSessionAsync(session1).Wait();
                
                var sessionId = session1.SessionId;
                
                // Reload from database
                var session2 = manager.GetSessionAsync(sessionId).Result;
                
                return session2 != null && session2.State == state;
            });
    }

    /// <summary>
    /// Property 8: Session persistence round-trip consistency
    /// For any Valid ChatSession，Load after saving to database，History Message content should remain consistent。
    /// Validates: Requirements 6.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionPersistence_History_ShouldBeConsistent()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            Gen.Choose(1, 10).ToArbitrary(),  // messageCount
            (userId, platform, messageCount) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context, enableCache: false);
                
                // Create session and add message
                var session1 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                var messageContents = new List<string>();
                for (int i = 0; i < messageCount; i++)
                {
                    var content = $"Message {i}";
                    messageContents.Add(content);
                    
                    var message = new ChatMessage
                    {
                        MessageId = Guid.NewGuid().ToString(),
                        SenderId = userId,
                        Content = content,
                        MessageType = ChatMessageType.Text,
                        Platform = platform,
                        Timestamp = DateTimeOffset.UtcNow
                    };
                    session1.AddMessage(message);
                }
                
                manager.UpdateSessionAsync(session1).Wait();
                var sessionId = session1.SessionId;
                
                // Reload from database
                var session2 = manager.GetSessionAsync(sessionId).Result;
                
                if (session2 == null || session2.History.Count != messageCount)
                    return false;
                
                // Verify message content consistency
                var loadedContents = session2.History.Select(m => m.Content).ToList();
                return messageContents.SequenceEqual(loadedContents);
            });
    }
    
    /// <summary>
    /// Property 8: Session persistence round-trip consistency
    /// For any Closed Session，Should not return this session when re-fetching。
    /// Validates: Requirements 6.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionPersistence_ClosedSession_ShouldNotBeReturned()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context, enableCache: false);
                
                // Create session
                var session1 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                var sessionId = session1.SessionId;
                
                // Close Session
                manager.CloseSessionAsync(sessionId).Wait();
                
                // Re-fetch session（should create a new session）
                var session2 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                
                // New session should have different SessionId
                return session2.SessionId != sessionId;
            });
    }

    /// <summary>
    /// Property 8: Session persistence round-trip consistency
    /// For any Session，Through SessionId Get should return the correct session。
    /// Validates: Requirements 6.5
    /// </summary>
    [Property(MaxTest = 100)]
    public Property SessionPersistence_GetBySessionId_ShouldReturnCorrectSession()
    {
        return Prop.ForAll(
            GenerateValidUserId().ToArbitrary(),
            GenerateValidPlatform().ToArbitrary(),
            (userId, platform) =>
            {
                using var context = TestDbContext.Create();
                var manager = CreateSessionManager(context, enableCache: false);
                
                // Create session
                var session1 = manager.GetOrCreateSessionAsync(userId, platform).Result;
                var sessionId = session1.SessionId;
                
                // Through SessionId Get
                var session2 = manager.GetSessionAsync(sessionId).Result;
                
                return session2 != null &&
                       session2.SessionId == sessionId &&
                       session2.UserId == userId &&
                       session2.Platform == platform;
            });
    }
    
    /// <summary>
    /// Property 8: Session persistence round-trip consistency
    /// For any Non-existent SessionId，GetSessionAsync should return null。
    /// Validates: Requirements 6.5
    /// </summary>
    [Fact]
    public async Task SessionPersistence_NonExistentSessionId_ShouldReturnNull()
    {
        using var context = TestDbContext.Create();
        var manager = CreateSessionManager(context, enableCache: false);
        
        var nonExistentId = Guid.NewGuid().ToString();
        var session = await manager.GetSessionAsync(nonExistentId);
        
        Assert.Null(session);
    }
    
    /// <summary>
    /// Property 8: Session persistence round-trip consistency
    /// For any Invalid SessionId Format，GetSessionAsync should return null。
    /// Validates: Requirements 6.5
    /// </summary>
    [Fact]
    public async Task SessionPersistence_InvalidSessionIdFormat_ShouldReturnNull()
    {
        using var context = TestDbContext.Create();
        var manager = CreateSessionManager(context, enableCache: false);
        
        var invalidId = "not-a-valid-guid";
        var session = await manager.GetSessionAsync(invalidId);
        
        Assert.Null(session);
    }
}
