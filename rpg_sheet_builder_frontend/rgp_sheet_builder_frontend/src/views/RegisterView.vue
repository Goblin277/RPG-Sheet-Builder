<template>
  <form @submit.prevent="register">
    <input v-model="username" placeholder="Имя пользователя" />
    <input v-model="email" placeholder="Email" />
    <input v-model="password" type="password" placeholder="Пароль" />
    <button type="submit">Зарегистрироваться</button>
    <p v-if="error">{{ error }}</p>
  </form>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import api from '../services/api';

const username = ref('');
const email = ref('');
const password = ref('');
const error = ref('');

const register = async () => {
  if (password.value.length < 6) {
    error.value = 'Пароль должен содержать минимум 6 символов';
    return;
  }

  try {
    await api.post('/Account/register', {
      username: username.value,
      email: email.value,
      password: password.value
    });
    error.value = '';
    alert('Регистрация успешна!');
  } catch (err: any) {
    error.value = err.response?.data || 'Ошибка регистрации';
  }
};

</script>
