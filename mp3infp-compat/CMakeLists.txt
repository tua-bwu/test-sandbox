cmake_minimum_required(VERSION 3.20)
project(mp3infp_compat_probe LANGUAGES CXX)

if(NOT WIN32)
  message(FATAL_ERROR "This project currently targets Windows only.")
endif()

add_library(mp3infp_compat_probe SHARED
  src/dllmain.cpp
  src/m4a_metadata.cpp
)

target_compile_features(mp3infp_compat_probe PRIVATE cxx_std_17)
target_compile_definitions(mp3infp_compat_probe PRIVATE WIN32_LEAN_AND_MEAN NOMINMAX)
set_target_properties(mp3infp_compat_probe PROPERTIES
  OUTPUT_NAME "mp3infp_compat_probe"
  PREFIX ""
)

enable_testing()
add_executable(m4a_metadata_tests
  tests/test_m4a_metadata.cpp
  src/m4a_metadata.cpp
)
target_compile_features(m4a_metadata_tests PRIVATE cxx_std_17)
add_test(NAME m4a_metadata_tests COMMAND m4a_metadata_tests)
