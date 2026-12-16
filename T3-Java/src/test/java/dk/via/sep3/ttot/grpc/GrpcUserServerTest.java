package dk.via.sep3.ttot.grpc;

import dk.via.sep3.ttot.model.User;
import dk.via.sep3.ttot.service.UserService;
import io.grpc.Status;
import io.grpc.stub.StreamObserver;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.mockito.ArgumentCaptor;
import org.mockito.Mockito;
import org.springframework.test.util.ReflectionTestUtils;
import ttot.grpc.CreateUserRequest;
import ttot.grpc.GetUserByIdRequest;
import ttot.grpc.GetUserByUsernameRequest;
import ttot.grpc.UserMessage;

import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class GrpcUserServerTest
{
  private UserService userService;
  private StreamObserver<UserMessage> observer;
  private GrpcUserServer server;

  @BeforeEach
  @SuppressWarnings("unchecked")
  void setUp()
  {
    userService = Mockito.mock(UserService.class);
    observer = Mockito.mock(StreamObserver.class);
    server = new GrpcUserServer(userService);
  }

  @Test
  void getUserByUsernameZero()
  {
    Mockito.when(userService.getByUsername("victor")).thenReturn(Optional.empty());

    server.getUserByUsername(GetUserByUsernameRequest.newBuilder().setUsername("victor").build(), observer);

    assertEquals(Status.Code.NOT_FOUND, error());
  }

  @Test
  void getUserByUsernameOne()
  {
    Mockito.when(userService.getByUsername("victor")).thenReturn(Optional.of(user(7, "victor", "1234")));

    server.getUserByUsername(GetUserByUsernameRequest.newBuilder().setUsername("victor").build(), observer);

    UserMessage sent = reply();
    assertEquals(7, sent.getId());
    assertEquals("victor", sent.getUsername());
    assertEquals("1234", sent.getPassword());
  }

  @Test
  void getUserByUsernameBoundaryNullPasswordBecomesEmpty()
  {
    Mockito.when(userService.getByUsername("victor")).thenReturn(Optional.of(user(7, "victor", null)));

    server.getUserByUsername(GetUserByUsernameRequest.newBuilder().setUsername("victor").build(), observer);

    assertEquals("", reply().getPassword());
  }

  @Test
  void getUserByUsernameException()
  {
    Mockito.when(userService.getByUsername("victor")).thenThrow(new IllegalStateException("no database"));

    server.getUserByUsername(GetUserByUsernameRequest.newBuilder().setUsername("victor").build(), observer);

    assertEquals(Status.Code.INTERNAL, error());
  }

  @Test
  void getUserByIdZero()
  {
    Mockito.when(userService.getById(7)).thenReturn(Optional.empty());

    server.getUserById(GetUserByIdRequest.newBuilder().setId(7).build(), observer);

    assertEquals(Status.Code.NOT_FOUND, error());
  }

  @Test
  void getUserByIdOneDoesNotSendThePassword()
  {
    Mockito.when(userService.getById(7)).thenReturn(Optional.of(user(7, "victor", "1234")));

    server.getUserById(GetUserByIdRequest.newBuilder().setId(7).build(), observer);

    UserMessage sent = reply();
    assertEquals("victor", sent.getUsername());
    assertEquals("", sent.getPassword());
  }

  @Test
  void getUserByIdException()
  {
    Mockito.when(userService.getById(7)).thenThrow(new IllegalStateException("no database"));

    server.getUserById(GetUserByIdRequest.newBuilder().setId(7).build(), observer);

    assertEquals(Status.Code.INTERNAL, error());
  }

  @Test
  void createUserOne()
  {
    Mockito.when(userService.register("victor", "1234")).thenReturn(Optional.of(user(7, "victor", "1234")));

    server.createUser(CreateUserRequest.newBuilder().setUsername("victor").setPassword("1234").build(), observer);

    assertEquals(7, reply().getId());
  }

  @Test
  void createUserExceptionUsernameTaken()
  {
    Mockito.when(userService.register("victor", "1234")).thenReturn(Optional.empty());

    server.createUser(CreateUserRequest.newBuilder().setUsername("victor").setPassword("1234").build(), observer);

    assertEquals(Status.Code.ALREADY_EXISTS, error());
  }

  @Test
  void createUserExceptionDatabaseDown()
  {
    Mockito.when(userService.register("victor", "1234")).thenThrow(new IllegalStateException("no database"));

    server.createUser(CreateUserRequest.newBuilder().setUsername("victor").setPassword("1234").build(), observer);

    assertEquals(Status.Code.INTERNAL, error());
  }

  private static User user(int id, String username, String password)
  {
    User user = new User(username, password);
    ReflectionTestUtils.setField(user, "id", id);
    return user;
  }

  private UserMessage reply()
  {
    ArgumentCaptor<UserMessage> reply = ArgumentCaptor.forClass(UserMessage.class);
    Mockito.verify(observer).onNext(reply.capture());
    Mockito.verify(observer).onCompleted();
    Mockito.verify(observer, Mockito.never()).onError(Mockito.any());
    return reply.getValue();
  }

  private Status.Code error()
  {
    ArgumentCaptor<Throwable> error = ArgumentCaptor.forClass(Throwable.class);
    Mockito.verify(observer).onError(error.capture());
    Mockito.verify(observer, Mockito.never()).onNext(Mockito.any());
    Mockito.verify(observer, Mockito.never()).onCompleted();
    return Status.fromThrowable(error.getValue()).getCode();
  }
}
