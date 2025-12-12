<template>
  <form @submit.prevent="login">
    <input v-model="email" placeholder="Email" />
    <input v-model="password" type="password" placeholder="Пароль" />
    <button type="submit">Войти</button>
    <p v-if="error">{{ error }}</p>
  </form>
</template>

<script setup lang="ts">
import { ref } from 'vue';
import api from '../services/api';
import { useAuthStore } from '../stores/authStore';
import { useRouter } from 'vue-router';

const email = ref('');
const password = ref('');
const error = ref('');
const auth = useAuthStore();
const router = useRouter();

const decodeUserId = (token: string): number | null => {
  try {
    const parts = token.split('.');
    if (parts.length < 2) {
      return null;
    }

    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    let padded = base64;
    while (padded.length % 4 !== 0) {
      padded += '=';
    }

    const payloadJson = atob(padded);
    const payload = JSON.parse(payloadJson);

    const claim = payload['nameid']
      ?? payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];

    return claim ? Number(claim) : null;
  } catch (err) {
    console.warn('Failed to decode token payload', err);
    return null;
  }
};

const login = async () => {
  try {
    const res = await api.post('/Account/login', {
      email: email.value,
      password: password.value
    });

    console.log('API response:', res.data);

    auth.setToken(res.data.token);

    const userId = res.data.userId ?? decodeUserId(res.data.token);

    auth.setUser(
      res.data.email ?? 'Неизвестно',
      res.data.username ?? res.data.Username ?? 'Неизвестно',
      userId ?? null
    );

    error.value = '';
    router.push('/profile');
  } catch (err: any) {
    error.value = err.response?.data || 'Ошибка входа';
  }
};
</script>
