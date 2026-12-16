package dk.via.sep3.ttot.service;

import dk.via.sep3.ttot.model.User;
import dk.via.sep3.ttot.repository.UserRepository;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.mockito.Mockito;

import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

class UserServiceTest
{
  private UserRepository userRepository;
  private UserService userService;

  @BeforeEach
  void setUp()
  {
    userRepository = Mockito.mock(UserRepository.class);
    userService = new UserService(userRepository);

    Mockito.when(userRepository.save(Mockito.any(User.class))).thenAnswer(call -> call.getArgument(0));
  }

  @Test
  void getByUsernameZero()
  {
    Mockito.when(userRepository.findByUsername("victor")).thenReturn(Optional.empty());

    assertTrue(userService.getByUsername("victor").isEmpty());
  }

  @Test
  void getByUsernameOne()
  {
    User victor = new User("victor", "1234");
    Mockito.when(userRepository.findByUsername("victor")).thenReturn(Optional.of(victor));

    assertSame(victor, userService.getByUsername("victor").orElseThrow());
  }

  @Test
  void getByIdZero()
  {
    Mockito.when(userRepository.findById(1)).thenReturn(Optional.empty());

    assertTrue(userService.getById(1).isEmpty());
  }

  @Test
  void getByIdOne()
  {
    User victor = new User("victor", "1234");
    Mockito.when(userRepository.findById(1)).thenReturn(Optional.of(victor));

    assertSame(victor, userService.getById(1).orElseThrow());
  }

  @Test
  void registerOne()
  {
    User created = userService.register("victor", "1234").orElseThrow();

    assertEquals("victor", created.getUsername());
    assertEquals("1234", created.getPassword());
    Mockito.verify(userRepository).save(created);
  }

  @Test
  void registerMany()
  {
    userService.register("victor", "1");
    userService.register("bator", "2");
    userService.register("martin", "3");

    Mockito.verify(userRepository, Mockito.times(3)).save(Mockito.any(User.class));
  }

  @Test
  void registerExceptionUsernameTaken()
  {
    Mockito.when(userRepository.existsByUsername("victor")).thenReturn(true);

    Optional<User> result = userService.register("victor", "1234");

    assertTrue(result.isEmpty());
    Mockito.verify(userRepository, Mockito.never()).save(Mockito.any());
  }
}
