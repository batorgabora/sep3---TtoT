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
  private User victor;

  @BeforeEach
  void setUp()
  {
    userRepository = Mockito.mock(UserRepository.class);
    userService = new UserService(userRepository);
    victor = new User("victor", "1234");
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
    Mockito.when(userRepository.findByUsername("victor")).thenReturn(Optional.of(victor));

    assertEquals(victor, userService.getByUsername("victor").get());
  }

  @Test
  void registerOne()
  {
    Mockito.when(userRepository.save(Mockito.any())).thenReturn(victor);

    assertEquals(victor, userService.register("victor", "1234").get());
  }

  @Test
  void registerExceptionUsernameTaken()
  {
    Mockito.when(userRepository.existsByUsername("victor")).thenReturn(true);

    assertTrue(userService.register("victor", "1234").isEmpty());
    Mockito.verify(userRepository, Mockito.never()).save(Mockito.any());
  }
}
