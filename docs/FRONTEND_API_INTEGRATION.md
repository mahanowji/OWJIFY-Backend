# OWJIFY Frontend API Integration Guide

This guide details how to seamlessly integrate the existing OWJIFY React frontend with the ASP.NET Core Clean Architecture backend.

---

## 1. Base API URL & Environment Configuration

Configure your React frontend environment file (`.env` or `.env.local`):

```bash
# REST API Base URL
VITE_API_BASE_URL=http://localhost:5000/api/v1
# SignalR Hub URLs
VITE_CHAT_HUB_URL=http://localhost:5000/hubs/chat
VITE_NOTIF_HUB_URL=http://localhost:5000/hubs/notifications
```

---

## 2. Standard Response Envelope

Every endpoint responds with the following contract:

```typescript
export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
  errors?: string[];
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}
```

---

## 3. Axios Interceptor with Automatic Token Refresh

Set up an Axios instance that attaches the JWT Bearer token and intercepts 401 Unauthorized errors to automatically rotate refresh tokens:

```typescript
import axios from 'axios';

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000/api/v1',
  headers: {
    'Content-Type': 'application/json',
  },
});

// Request Interceptor: Attach Access Token
api.interceptors.request.use((config) => {
  const token = localStorage.getItem('accessToken');
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// Response Interceptor: Handle 401 & Refresh Token Rotation
let isRefreshing = false;
let failedQueue: Array<{ resolve: (value: any) => void; reject: (reason?: any) => void }> = [];

const processQueue = (error: any, token: string | null = null) => {
  failedQueue.forEach((prom) => {
    if (error) {
      prom.reject(error);
    } else {
      prom.resolve(token);
    }
  });
  failedQueue = [];
};

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;

    if (error.response?.status === 401 && !originalRequest._retry) {
      if (isRefreshing) {
        return new Promise((resolve, reject) => {
          failedQueue.push({ resolve, reject });
        })
          .then((token) => {
            originalRequest.headers.Authorization = `Bearer ${token}`;
            return api(originalRequest);
          })
          .catch((err) => Promise.reject(err));
      }

      originalRequest._retry = true;
      isRefreshing = true;

      const accessToken = localStorage.getItem('accessToken');
      const refreshToken = localStorage.getItem('refreshToken');

      if (!refreshToken || !accessToken) {
        localStorage.clear();
        window.location.href = '/login';
        return Promise.reject(error);
      }

      try {
        const refreshRes = await axios.post(
          `${api.defaults.baseURL}/auth/refresh-token`,
          { accessToken, refreshToken }
        );

        const newAuth = refreshRes.data.data;
        localStorage.setItem('accessToken', newAuth.accessToken);
        localStorage.setItem('refreshToken', newAuth.refreshToken);

        api.defaults.headers.common.Authorization = `Bearer ${newAuth.accessToken}`;
        processQueue(null, newAuth.accessToken);

        originalRequest.headers.Authorization = `Bearer ${newAuth.accessToken}`;
        return api(originalRequest);
      } catch (refreshErr) {
        processQueue(refreshErr, null);
        localStorage.clear();
        window.location.href = '/login';
        return Promise.reject(refreshErr);
      } finally {
        isRefreshing = false;
      }
    }

    if (error.response?.status === 403) {
      console.error('Forbidden: User lacks permission for this resource.');
    }

    return Promise.reject(error);
  }
);

export default api;
```

---

## 4. SignalR Real-Time Integration

Install the official Microsoft SignalR client:

```bash
npm install @microsoft/signalr
```

### Chat Hub Connection

```typescript
import * as signalR from '@microsoft/signalr';

export const createChatConnection = (conversationId: string) => {
  const connection = new signalR.HubConnectionBuilder()
    .withUrl(import.meta.env.VITE_CHAT_HUB_URL, {
      accessTokenFactory: () => localStorage.getItem('accessToken') || '',
    })
    .withAutomaticReconnect()
    .build();

  connection.start().then(async () => {
    console.log('Connected to Chat Hub');
    await connection.invoke('JoinConversation', conversationId);
  });

  return connection;
};
```

### Notification Hub Connection

```typescript
import * as signalR from '@microsoft/signalr';

export const createNotificationConnection = (onNotification: (notif: any) => void) => {
  const connection = new signalR.HubConnectionBuilder()
    .withUrl(import.meta.env.VITE_NOTIF_HUB_URL, {
      accessTokenFactory: () => localStorage.getItem('accessToken') || '',
    })
    .withAutomaticReconnect()
    .build();

  connection.on('ReceiveNotification', (notification) => {
    onNotification(notification);
  });

  connection.start().then(() => console.log('Connected to Notification Hub'));

  return connection;
};
```

---

## 5. File Uploads (multipart/form-data)

Upload avatars, portfolio attachments, and images through the centralized `/api/v1/files/upload` endpoint:

```typescript
export const uploadFile = async (file: File, category: 'avatar' | 'portfolio' | 'advertisement' | 'ticket') => {
  const formData = new FormData();
  formData.append('file', file);
  formData.append('category', category);

  const res = await api.post('/files/upload', formData, {
    headers: {
      'Content-Type': 'multipart/form-data',
    },
  });

  return res.data.data.fileUrl; // e.g. "/uploads/avatar/3a7b-guid.png"
};
```

---

## 6. End-to-End Workflow Examples

### 1. Customer-to-Professional Conversion

```typescript
export const convertToProfessional = async (headline: string, years: number, bio: string, skills: string[]) => {
  const res = await api.post('/auth/convert-to-professional', {
    professionalHeadline: headline,
    experienceYears: years,
    biography: bio,
    skillIds: skills,
  });

  // Update stored tokens and role
  const auth = res.data.data;
  localStorage.setItem('accessToken', auth.accessToken);
  localStorage.setItem('refreshToken', auth.refreshToken);
  localStorage.setItem('role', auth.role);

  return auth;
};
```

### 2. Service Request & Review Flow

1. Customer publishes request:
   ```typescript
   const req = await api.post('/service-requests', {
     professionalProfileId: '74c243ee-3f6c-482a-a9da-f1797c555eb3',
     title: 'Build modern landing page',
     description: 'Need a responsive Next.js landing page with tailwind styling',
     budget: 800,
   });
   ```
2. Professional accepts or completes:
   ```typescript
   await api.patch(`/service-requests/${requestId}/status`, { newStatus: 'Accepted' });
   await api.patch(`/service-requests/${requestId}/status`, { newStatus: 'Completed' });
   ```
3. Customer submits review (automatically checks completion & recalculates rating):
   ```typescript
   await api.post('/reviews', {
     serviceRequestId: requestId,
     rating: 5,
     qualityRating: 5,
     communicationRating: 5,
     timelinessRating: 5,
     comment: 'Outstanding quality and prompt communication!',
   });
   ```
