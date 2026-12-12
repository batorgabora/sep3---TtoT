package dk.via.sep3.ttot;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;

@SpringBootApplication
public class TtotServerApplication
{
  public static void main(String[] args)
  {
    SpringApplication.run(TtotServerApplication.class, args);
    System.out.println("is this project your refrigerator? cuz its running");
  }
}
